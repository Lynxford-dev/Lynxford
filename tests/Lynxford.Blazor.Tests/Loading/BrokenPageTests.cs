using Bunit;
using Lynxford.Operations;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

public sealed class BrokenPageTests : BunitContext
{
    private const string Told = "Something went wrong. Try again.";

    public BrokenPageTests()
    {
        Services.AddMediator((Mediator.MediatorOptions o) => o.ServiceLifetime = ServiceLifetime.Scoped);
        Services.AddOperationScopes();
        Services.AddSingleton(new VisitServer());
        Services.AddLynxfordBlazor();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [InlineData("button.ours")]
    [InlineData("tr[data-lynx-row]")]
    public async Task A_click_that_breaks_is_told_and_what_was_typed_stays(string where)
    {
        var page = Render<BrokenLayout>();
        await page.Find(".typed").ChangeAsync(new ChangeEventArgs { Value = "half a letter" });

        await page.Find(where).ClickAsync(new());

        await page.WaitForAssertionAsync(() => Assert.Equal(Told, page.Find(".lynx-toast span").TextContent));
        Assert.Equal("half a letter", page.Find(".typed").GetAttribute("value"));
    }

    [Fact]
    public async Task A_page_that_breaks_gives_way_to_a_message_until_it_is_tried_again()
    {
        var page = Render<BrokenLayout>();

        await page.Find("button.plain").ClickAsync(new());
        Assert.Equal(Told, page.Find(".lynx-failure p").TextContent);
        Assert.Empty(page.FindAll(".typed"));

        await page.Find(".lynx-failure button").ClickAsync(new());
        Assert.Single(page.FindAll(".typed"));
    }

    [Fact]
    public async Task After_a_broken_page_the_next_one_is_shown()
    {
        var page = Render<BrokenLayout>();
        await page.Find("button.plain").ClickAsync(new());

        // A layout is drawn again when the user goes on.
        page.Render();

        Assert.Empty(page.FindAll(".lynx-failure"));
    }
}
