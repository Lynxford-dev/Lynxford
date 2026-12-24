#pragma warning disable VSTHRD003 // The test itself ends the tasks it waits for.
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Lynxford.Blazor.Tests;

// What the audit of December 2026 found in menus, dialogs, tabs and loading.
public sealed class OverlayEdgeTests : ComponentTest
{
    [Fact]
    public async Task Clicks_the_page_listens_to_reach_it_and_none_reaches_the_row()
    {
        var page = Render<EdgePage>();

        await page.Find("td .lynx-dropdown").ClickAsync(new());
        await page.Find("[aria-haspopup=menu]").ClickAsync(new());
        await page.FindAll("[role=menuitem]")[1].ClickAsync(new());
        await page.Find("[aria-haspopup=menu]").ClickAsync(new());
        var link = page.Find("a[role=menuitem]");
        Assert.Contains("lynx-item--danger", link.ClassList);
        await link.ClickAsync(new());

        Assert.Equal(["dropdown", "menu", "item", "menu", "link"], page.Instance.Hits);
    }

    [Fact]
    public void Style_role_and_label_of_the_page_reach_the_element()
    {
        var page = Render<EdgePage>();

        Assert.Contains("margin:3px", page.Find(".lynx-avatar").GetAttribute("style"), StringComparison.Ordinal);
        Assert.Contains("--lynx-hue", page.Find(".lynx-avatar").GetAttribute("style"), StringComparison.Ordinal);
        Assert.Equal("note", page.Find(".lynx-alert").GetAttribute("role"));
        Assert.Equal("Parts", page.Find("[role=tablist]").GetAttribute("aria-label"));
        Assert.Equal("x", Render<LynxLoader>(p => p.AddUnmatched("id", "x")).Find(".lynx-loader").Id);
    }

    [Fact]
    public async Task A_menu_that_becomes_disabled_closes()
    {
        var page = Render<EdgePage>();
        await page.Find("[aria-haspopup=menu]").ClickAsync(new());

        page.Render(p => p.Add(x => x.Off, true));

        await page.WaitForAssertionAsync(() => Assert.Empty(page.FindAll("[role=menuitem]")));
    }

    [Fact]
    public async Task What_breaks_in_the_page_after_a_filter_is_told()
    {
        var page = Render<EdgePage>();
        await page.FindAll(".lynx-dropdown")[1].ClickAsync(new());

        await page.Find(".lynx-popup input").ChangeAsync(Typed(true));

        await page.WaitForAssertionAsync(() => Assert.Single(page.FindAll(".lynx-toast")));
    }

    [Fact]
    public async Task A_new_title_leaves_the_user_on_the_tab_and_two_tabs_may_share_one()
    {
        var page = Render<EdgePage>();
        await page.FindAll("[role=tab]")[1].ClickAsync(new());
        page.Render(p => p.Add(x => x.Second, "Orders (4)"));
        Assert.Single(page.FindAll("#two"));

        await page.FindAll("[role=tab]")[3].ClickAsync(new());

        Assert.Single(page.FindAll("#four"));
    }

    [Fact]
    public async Task An_answer_of_another_type_is_an_error_not_a_refusal()
    {
        var page = Render<OverlayPage>();
        var answer = page.InvokeAsync(() => Get<LynxDialogs>().ShowAsync<NameDialog, int>());

        await page.InvokeAsync(() => page.FindComponent<NameDialog>().Instance.Dialog.Done("five"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => answer);
    }

    [Fact]
    public async Task When_the_host_goes_whoever_asked_gets_an_answer()
    {
        var host = Render<LynxHost>();
        var answer = host.InvokeAsync(() => Get<LynxDialogs>().ConfirmAsync("Delete?", "For ever.", "Delete"));

        await DisposeComponentsAsync();

        Assert.False(await answer.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task A_dialog_opened_by_the_new_page_stays()
    {
        var host = Render<LynxHost>();
        var navigation = Get<NavigationManager>();
        // Drawn before the host hears of the new address, as a page is by the router.
        navigation.LocationChanged += (_, _) => { };
        var old = host.InvokeAsync(() => Get<LynxDialogs>().ConfirmAsync("Old", "", "Yes"));
        Get<LynxDialogs>().Open[0].Path = "http://localhost/old";
        await host.InvokeAsync(() => navigation.NavigateTo("/new"));

        Assert.False(await old.WaitAsync(TimeSpan.FromSeconds(5)));
        _ = host.InvokeAsync(() => Get<LynxDialogs>().ConfirmAsync("New", "", "Yes"));
        Assert.Single(host.FindAll(".lynx-dialog"));
        Assert.Equal("http://localhost/new", Get<LynxDialogs>().Open[0].Path);
    }

    [Fact]
    public void A_second_host_is_refused()
    {
        Render<LynxHost>();

        Assert.Throws<InvalidOperationException>(() => Render<LynxHost>());
    }

    [Fact]
    public async Task Without_its_script_the_theme_still_changes_and_a_menu_says_so()
    {
        Services.AddSingleton<IJSRuntime>(new DeadScript());
        var theme = Render<LynxThemeProvider>(p => p.Add(x => x.Theme, LynxTheme.Light).Add(x => x.Nonce, "n1"));
        theme.Render(p => p.Add(x => x.Theme, LynxTheme.Dark));
        await theme.WaitForAssertionAsync(() => Assert.Contains(LynxTheme.Dark.Css, theme.Find("style").TextContent, StringComparison.Ordinal));

        var page = Render<OverlayPage>();
        await page.Find("[aria-haspopup=menu]").ClickAsync(new());

        await page.WaitForAssertionAsync(() => Assert.Single(page.FindAll(".lynx-toast")));
        Assert.Empty(page.FindAll(".lynx-popup"));
    }

    [Fact]
    public async Task A_timeout_of_somebody_else_is_told()
    {
        var host = Render<LynxHost>();

        var done = await host.InvokeAsync(() => Get<PageGuard>().RunAsync(() => throw new TaskCanceledException("HttpClient.Timeout", new TimeoutException()), "x"));

        Assert.False(done);
        await host.WaitForAssertionAsync(() => Assert.Single(host.FindAll(".lynx-toast")));
    }

    [Fact]
    public async Task A_reload_that_failed_leaves_what_was_typed()
    {
        Render<LynxHost>();
        var part = Render<LynxLoad<int>>(p => p.Add(x => x.Operation, new GetPrice("tea")).Add(x => x.ChildContent, n => $"<input class='typed' value='{n}' />"));
        Prices.Answer("tea", 5);
        await part.WaitForAssertionAsync(() => Assert.Single(part.FindAll(".typed")));

        var again = part.InvokeAsync(part.Instance.ReloadAsync);
        Prices.Break("tea");
        await again;

        Assert.Single(part.FindAll(".typed"));
    }

    [Fact]
    public void A_pager_past_the_end_goes_back_to_the_last_page()
    {
        var asked = new List<int>();

        Render<LynxPager>(p => p.Add(x => x.Page, 5).Add(x => x.Total, 60).Add(x => x.PageChanged, to => asked.Add(to)));

        Assert.Equal([1], asked);
    }

    [Fact]
    public void Another_picture_replaces_the_one_of_the_loader()
    {
        var loader = Render<LynxLoader>(p => p.Add(x => x.Image, "a.svg"));

        loader.Render(p => p.Add(x => x.Image, "b.svg"));

        Assert.Equal("b.svg", loader.Find("img").GetAttribute("src"));
    }

    [Fact]
    public void Without_a_scope_for_every_operation_the_components_refuse_to_work()
    {
        var services = new ServiceCollection().AddLogging();
        services.AddMediator((Mediator.MediatorOptions o) => o.ServiceLifetime = ServiceLifetime.Scoped);
        services.AddLynxfordBlazor();
        using var app = services.BuildServiceProvider();
        using var tab = app.CreateScope();

        var error = Assert.Throws<InvalidOperationException>(() => tab.ServiceProvider.GetRequiredService<SafeSender>());

        Assert.Contains("AddOperationScopes", error.Message, StringComparison.Ordinal);
    }

    private sealed class DeadScript : IJSRuntime
    {
        public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) => throw new JSException("Failed to fetch dynamically imported module");

        public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<T>(identifier, args);
    }
}
