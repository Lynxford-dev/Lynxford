using Bunit;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor.Tests;

public sealed class LynxPickTests : BunitContext
{
    private static readonly LynxOption<int?>[] Cities = [new(1, "Kyiv", "capital"), new(2, "Lviv"), new(3, "Odesa")];
    private int? value = 2;
    private string? code;

    public LynxPickTests()
    {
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
