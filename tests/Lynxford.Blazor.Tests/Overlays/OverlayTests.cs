using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

public sealed class OverlayTests : BunitContext
{
    private readonly ManualTime time = new();
    private readonly IRenderedComponent<OverlayPage> page;

    public OverlayTests()
    {
        Services.AddSingleton<TimeProvider>(time);
        Services.AddLynxfordBlazor();
        JSInterop.Mode = JSRuntimeMode.Loose;
        page = Render<OverlayPage>();
    }

    private LynxDialogs Dialogs => Services.GetRequiredService<LynxDialogs>();
    private LynxToasts Toasts => Services.GetRequiredService<LynxToasts>();

    [Fact]
    public async Task A_dialog_gets_its_parameters_and_answers_with_a_value()
    {
        var answer = page.InvokeAsync(() => Dialogs.ShowAsync<NameDialog, int>(new() { { d => d.Title, "Anna" }, { d => d.Greeting, "Hi" } }));
        Assert.Equal("Anna", page.Find(".lynx-dialog__title").TextContent);
        Assert.Equal("Hi", page.Find(".lynx-dialog__subtitle").TextContent);

        await page.Find(".ok").ClickAsync(new());

        Assert.Equal(4, await answer);
        Assert.Empty(page.FindAll(".lynx-dialog"));
    }

    [Fact]
    public async Task A_cancelled_dialog_answers_false_unless_it_had_saved_something()
    {
        var first = page.InvokeAsync(() => Dialogs.ShowAsync<NameDialog>());
        await page.Find(".lynx-close").ClickAsync(new());
        Assert.False(await first);

        var second = page.InvokeAsync(() => Dialogs.ShowAsync<NameDialog>());
        page.FindComponent<NameDialog>().Instance.Dialog.Saved = true;
        await page.Find(".lynx-close").ClickAsync(new());
        Assert.True(await second);
    }

    [Fact]
    public async Task A_dialog_does_not_close_while_its_form_is_saving()
    {
        var answer = page.InvokeAsync(() => Dialogs.ShowAsync<NameDialog>());
        var dialog = page.FindComponent<NameDialog>().Instance.Dialog;

        dialog.Saving = true;
        await page.Find(".lynx-close").ClickAsync(new());
        Assert.False(answer.IsCompleted);

        dialog.Saving = false;
        await page.Find(".lynx-close").ClickAsync(new());
        Assert.False(await answer);
    }

    [Fact]
    public async Task Repeated_clicks_open_one_dialog_and_only_the_first_gets_its_answer()
    {
        var first = page.InvokeAsync(() => Dialogs.ConfirmAsync("Delete?", "For good.", "Delete"));
        var second = page.InvokeAsync(() => Dialogs.ConfirmAsync("Delete?", "For good.", "Delete"));
        Assert.Single(page.FindAll(".lynx-dialog"));

        await page.FindAll(".lynx-dialog__foot button")[1].ClickAsync(new());

        Assert.True(await first);
        // Or the order would be deleted, or paid for, once per click.
        Assert.False(await second);
    }

    [Fact]
    public async Task Two_different_questions_are_two_dialogs()
    {
        _ = page.InvokeAsync(() => Dialogs.ConfirmAsync("Delete Ann?", "For good.", "Delete"));
        _ = page.InvokeAsync(() => Dialogs.ConfirmAsync("Delete Bob?", "For good.", "Delete"));

        await page.WaitForAssertionAsync(() => Assert.Equal(2, page.FindAll(".lynx-dialog").Count));
    }

    [Fact]
    public async Task A_dialog_that_breaks_is_closed_and_the_page_lives_on()
    {
        Assert.False(await page.InvokeAsync(() => Dialogs.ShowAsync<NameDialog>(new() { { d => d.Broken, true } })));

        await page.WaitForAssertionAsync(() => Assert.Contains("because of an error", page.Find(".lynx-toast").TextContent, StringComparison.Ordinal));
        Assert.Empty(page.FindAll(".lynx-dialog-layer"));
    }

    [Fact]
    public async Task Going_to_another_page_closes_the_dialog()
    {
        var answer = page.InvokeAsync(() => Dialogs.ShowAsync<NameDialog>());

        await page.InvokeAsync(() => Services.GetRequiredService<NavigationManager>().NavigateTo("/other"));

        Assert.False(await answer);
    }

    [Fact]
    public async Task Another_filter_in_the_address_does_not_close_a_dialog()
    {
        var answer = page.InvokeAsync(() => Dialogs.ShowAsync<NameDialog>());

        await page.InvokeAsync(() => Services.GetRequiredService<NavigationManager>().NavigateTo("?status=new"));

        Assert.False(answer.IsCompleted);
        Assert.NotNull(page.Find("[role=dialog]"));
    }

    [Fact]
    public async Task Without_a_host_a_dialog_says_what_is_missing()
    {
        await using var other = new BunitContext();
        other.Services.AddLynxfordBlazor();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => other.Services.GetRequiredService<LynxDialogs>().ShowAsync<NameDialog>());

        Assert.Contains("<LynxHost />", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_toast_goes_away_by_itself_and_bad_news_later()
    {
        await page.InvokeAsync(() =>
        {
            Toasts.Error("No connection");
            Toasts.Success("Saved");
        });
        Assert.Equal(["No connection", "Saved"], Shown());

        time.Pass(TimeSpan.FromSeconds(6));
        await page.WaitForAssertionAsync(() => Assert.Equal(["No connection"], Shown()));

        time.Pass(TimeSpan.FromSeconds(6));
        await page.WaitForAssertionAsync(() => Assert.Empty(Shown()));
    }

    [Fact]
    public async Task Five_toasts_are_shown_and_the_rest_wait_their_turn_the_same_text_too()
    {
        await page.InvokeAsync(() =>
        {
            for (var i = 0; i < 5; i++) Toasts.Success("Saved");
            Toasts.Info("Sixth");
            Toasts.Info("Seventh");
        });
        Assert.Equal(Enumerable.Repeat("Saved", 5), Shown());

        await page.Find(".lynx-toast button").ClickAsync(new());
        Assert.Equal(["Saved", "Saved", "Saved", "Saved", "Sixth"], Shown());

        // The sixth has been on the screen for less than its time when the first ones go.
        time.Pass(TimeSpan.FromSeconds(3));
        await page.Find(".lynx-toast button").ClickAsync(new());
        time.Pass(TimeSpan.FromSeconds(3));
        await page.WaitForAssertionAsync(() => Assert.Equal(["Seventh"], Shown()));
    }

    private IEnumerable<string> Shown() => page.FindAll(".lynx-toast span").Select(t => t.TextContent);

    [Fact]
    public async Task A_menu_closes_before_its_action_runs()
    {
        var button = page.Find("[aria-haspopup=menu]");
        Assert.Equal("Row", button.GetAttribute("aria-label"));
        await button.ClickAsync(new());
        Assert.Equal("true", page.Find("[aria-haspopup=menu]").GetAttribute("aria-expanded"));

        await page.FindAll("[role=menuitem]")[1].ClickAsync(new());

        Assert.Equal([2], page.Instance.Done);
        Assert.Empty(page.FindAll(".lynx-popup"));
    }

    [Fact]
    public async Task A_popup_opens_at_its_button_even_when_the_page_gave_the_button_an_id()
    {
        var button = page.Find("[aria-haspopup=menu]");
        await button.ClickAsync(new());

        Assert.Equal("row-menu", button.Id);
        Assert.Equal("row-menu", page.FindComponent<PopupSlot>().Instance.Popup.Anchor);
    }

    [Fact]
    public async Task What_breaks_in_a_popup_reaches_the_pages_own_error_boundary()
    {
        var broken = Render<BrokenPopupPage>();

        await broken.Find(".lynx-dropdown").ClickAsync(new());

        await broken.WaitForAssertionAsync(() => Assert.Equal("Cannot show this", broken.Find(".caught").TextContent));
        Assert.Empty(broken.FindAll(".lynx-popup"));
    }

    [Fact]
    public async Task A_menu_item_that_breaks_says_so_and_the_page_lives_on()
    {
        var broken = Render<BrokenPopupPage>();

        await broken.Find("[aria-haspopup=menu]").ClickAsync(new());
        await broken.Find("[role=menuitem]").ClickAsync(new());

        await broken.WaitForAssertionAsync(() => Assert.Equal("Something went wrong. Try again.", broken.Find(".lynx-toast span").TextContent));
        Assert.Single(broken.FindAll(".lynx-dropdown"));
    }

    [Fact]
    public async Task A_filter_stays_open_while_values_are_ticked_and_shows_them()
    {
        await page.Find(".lynx-dropdown").ClickAsync(new());

        await page.FindAll(".lynx-popup input")[1].ChangeAsync(new ChangeEventArgs { Value = true });
        Assert.Equal("Large", page.Find(".lynx-count").TextContent);
        await page.FindAll(".lynx-popup input")[0].ChangeAsync(new ChangeEventArgs { Value = true });

        Assert.Equal("2", page.Find(".lynx-count").TextContent);
        Assert.Equal([2, 1], page.Instance.Picked);
        Assert.True(page.FindAll(".lynx-popup input")[0].HasAttribute("checked"));

        await page.Find(".lynx-item--clear").ClickAsync(new());
        Assert.Empty(page.Instance.Picked);
    }
}
