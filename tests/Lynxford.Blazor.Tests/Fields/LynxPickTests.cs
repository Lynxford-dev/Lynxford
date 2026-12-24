using Bunit;
using Lynxford.Operations;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

public sealed class LynxPickTests : BunitContext
{
    private static readonly LynxOption<int?>[] Cities = [new(1, "Kyiv", "capital"), new(2, "Lviv"), new(3, "Odesa")];
    private int? value = 2;
    private readonly VisitServer server = new();
    private string? code;

    public LynxPickTests()
    {
        Services.AddMediator((Mediator.MediatorOptions o) => o.ServiceLifetime = ServiceLifetime.Scoped);
        Services.AddOperationScopes();
        Services.AddSingleton(server);
        Services.AddLynxfordBlazor();
        JSInterop.Mode = JSRuntimeMode.Loose;
        Host = Render<LynxHost>();
    }

    private IRenderedComponent<LynxHost> Host { get; }

    [Fact]
    public async Task Typing_narrows_the_list_and_a_click_picks()
    {
        var field = Pick();
        Assert.Equal("Lviv", field.Find("input").GetAttribute("value"));

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "CAP" });
        Assert.Equal("Kyiv", Assert.Single(Host.FindAll("[role=option] span")).TextContent);
        await Host.Find("[role=option]").ClickAsync(new());

        Assert.Equal(1, value);
        Assert.Empty(Host.FindAll(".lynx-popup"));
    }

    [Fact]
    public async Task An_option_can_look_the_way_the_page_draws_it()
    {
        var field = Render<LynxPick<int?>>(p => p.Add(x => x.Options, Cities).Add(x => x.Value, 2)
            .Add(x => x.OptionContent, city => $"<b>{city.Text}!</b>"));
        await field.Find("input").ClickAsync(new());

        Assert.Equal(["Kyiv!", "Lviv!", "Odesa!"], Host.FindAll("[role=option] b").Select(b => b.TextContent));
        Assert.Equal("Lviv", field.Find("input").GetAttribute("value"));
    }

    [Fact]
    public async Task Opening_shows_everything_and_marks_the_value()
    {
        await Pick().Find("input").ClickAsync(new());

        Assert.Equal(3, Host.FindAll("[role=option]").Count);
        Assert.Equal("Lviv", Host.Find("[aria-selected=true]").TextContent.Trim());
    }

    [Fact]
    public async Task Text_that_was_not_picked_gives_way_to_the_value_and_an_empty_one_clears_it()
    {
        var field = Pick();

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "Kh" });
        Assert.Equal("Nothing found", Host.Find(".lynx-popup").TextContent.Trim());
        await field.Find("input").FocusOutAsync(new());
        Assert.Equal(("Lviv", 2), (field.Find("input").GetAttribute("value"), value));

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "" });
        await field.Find("input").FocusOutAsync(new());
        Assert.Null(value);
    }

    [Fact]
    public async Task With_Other_a_text_off_the_list_is_a_value()
    {
        var field = Render<LynxPick<string>>(p => p
            .Add(x => x.ValueChanged, v => code = v)
            .Add(x => x.Options, [new("2650", "2650 · Central")])
            .Add(x => x.Other, text => text));

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = " 9999 " });
        await field.Find("input").FocusOutAsync(new());

        Assert.Equal("9999", code);
    }

    [Fact]
    public async Task After_a_text_off_the_list_the_old_name_does_not_come_back()
    {
        IRenderedComponent<LynxPick<string>> field = default!;
        field = Render<LynxPick<string>>(p => p
            .Add(x => x.Value, "2650").Add(x => x.Text, "2650 · Central")
            .Add(x => x.ValueChanged, v => field.Render(again => again.Add(x => x.Value, v)))
            .Add(x => x.Search, (_, _) => Task.FromResult<IReadOnlyList<LynxOption<string>>>([]))
            .Add(x => x.Other, text => text));
        Assert.Equal("2650 · Central", field.Find("input").GetAttribute("value"));

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "9999" });
        await field.Find("input").FocusOutAsync(new());

        Assert.Equal("9999", field.Find("input").GetAttribute("value"));
    }

    [Fact]
    public async Task A_name_that_two_have_is_chosen_only_from_the_list()
    {
        var given = new List<int?>();
        var field = Render<LynxPick<int?>>(p => p.Add(x => x.ValueChanged, given.Add)
            .Add(x => x.Options, [new(1, "Olena Bondar", "Kyiv"), new(2, "Olena Bondar", "Lviv"), new(3, "Ivan Koval")]));

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "olena bondar" });
        await field.InvokeAsync(field.Instance.FinishAsync);
        field.Render();
        Assert.Empty(given);
        Assert.Equal("Choose one from the list.", field.Find(".lynx-help").TextContent);

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "ivan koval" });
        await field.InvokeAsync(field.Instance.FinishAsync);
        Assert.Equal([3], given);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task A_locked_field_does_not_open_its_list(bool disabled, bool readOnly)
    {
        var field = Render<LynxPick<int?>>(p => p.Add(x => x.Options, Cities).Add(x => x.Disabled, disabled).Add(x => x.ReadOnly, readOnly));

        await field.Find("input").ClickAsync(new());

        Assert.Empty(Host.FindAll("[role=option]"));
    }

    [Fact]
    public void A_value_nobody_has_given_yet_is_an_empty_field()
    {
        Assert.Null(Render<LynxPick<Guid>>(p => p.Add(x => x.Options, [new(Guid.NewGuid(), "Ann")])).Find("input").GetAttribute("value"));
        // Unless it is one of the options.
        Assert.Equal("None", Render<LynxPick<int>>(p => p.Add(x => x.Options, [new(0, "None")])).Find("input").GetAttribute("value"));
    }

    [Fact]
    public async Task A_late_answer_to_an_earlier_search_is_dropped()
    {
        using var a = new SemaphoreSlim(0);
        using var ab = new SemaphoreSlim(0);
        var field = Render<LynxPick<int?>>(p => p.Add(x => x.Search, async (text, _) =>
        {
            await (text == "a" ? a : ab).WaitAsync(CancellationToken.None);
            return [new(7, "found " + text)];
        }));

        var first = field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "a" });
        var second = field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "ab" });
        ab.Release();
        await second;
        a.Release();
        await first;

        Assert.Equal("found ab", Assert.Single(Host.FindAll("[role=option]")).TextContent.Trim());
    }

    [Fact]
    public async Task A_search_that_needs_letters_asks_for_them_before_it_says_nothing_found()
    {
        var field = Render<LynxPick<int?>>(p => p.Add(x => x.Search, (_, _) => Task.FromResult<IReadOnlyList<LynxOption<int?>>>([])));

        await field.Find("input").ClickAsync(new());
        Assert.Equal("Start typing to search", Host.Find(".lynx-popup").TextContent.Trim());

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "Kh" });
        Assert.Equal("Nothing found", Host.Find(".lynx-popup").TextContent.Trim());

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "" });
        Assert.Equal("Start typing to search", Host.Find(".lynx-popup").TextContent.Trim());
    }

    [Fact]
    public void A_given_list_has_an_arrow_and_a_search_has_none()
    {
        Assert.True(Pick().Find("input").HasAttribute("data-lynx-arrow"));
        Assert.False(Render<LynxPick<int?>>(p => p.Add(x => x.Search, (_, _) => Task.FromResult<IReadOnlyList<LynxOption<int?>>>(Cities)))
            .Find("input").HasAttribute("data-lynx-arrow"));
    }

    [Fact]
    public async Task A_search_that_breaks_says_so_and_the_next_one_works()
    {
        var away = true;
        var field = Render<LynxPick<int?>>(p => p.Add(x => x.Search, (_, _) =>
            away ? throw new InvalidOperationException("Server=secret") : Task.FromResult<IReadOnlyList<LynxOption<int?>>>(Cities)));

        await field.Find("input").ClickAsync(new());
        Assert.Equal("Something went wrong. Try again.", Host.Find(".lynx-popup").TextContent.Trim());

        away = false;
        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "a" });
        Assert.Equal(3, Host.FindAll("[role=option]").Count);
    }

    [Fact]
    public async Task Enter_in_the_field_sends_what_is_typed_and_not_the_old_value()
    {
        var page = Render<BookVisitForm>();

        await page.FindAll("[role=combobox]")[0].ChangeAsync(new ChangeEventArgs { Value = "Zed" });
        await page.Find("form").SubmitAsync();
        Assert.Empty(server.Booked);
        Assert.Contains("Choose one from the list.", page.Markup, StringComparison.Ordinal);

        await page.FindAll("[role=combobox]")[0].ChangeAsync(new ChangeEventArgs { Value = "ann" });
        await page.FindAll("[role=combobox]")[1].ChangeAsync(new ChangeEventArgs { Value = "12" });
        await page.Find("form").SubmitAsync();

        Assert.Equal((BookVisitForm.Ann, "12"), (Assert.Single(server.Booked).NurseId, server.Booked[0].Room));
    }

    private IRenderedComponent<LynxPick<int?>> Pick()
    {
        IRenderedComponent<LynxPick<int?>> field = default!;
        field = Render<LynxPick<int?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, v =>
            {
                value = v;
                field.Render(again => again.Add(x => x.Value, v));
            })
            .Add(x => x.Options, Cities));
        return field;
    }
}
