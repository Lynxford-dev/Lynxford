using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

public sealed class NavTests : BunitContext
{
    public NavTests() => Services.AddLynxfordBlazor();

    [Theory]
    [InlineData("clients/5", "clients", true)]
    [InlineData("clients", "clients", true)]
    [InlineData("reports", "clients", false)]
    [InlineData("", "", true)]
    [InlineData("clients", "", false)]
    public void An_item_is_marked_on_its_page_and_below_it_but_the_start_page_only_on_itself(string at, string href, bool marked)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(at);

        var item = Render<LynxNavItem>(p => p.Add(i => i.Title, "One").Add(i => i.Href, href));

        Assert.Equal(marked, item.Find("a").HasAttribute("aria-current"));
    }

    [Fact]
    public void An_item_that_leads_nowhere_is_no_link_and_says_why()
    {
        var item = Render<LynxNavItem>(p => p.Add(i => i.Title, "Chats").Add(i => i.Href, "chats").Add(i => i.Disabled, true).Add(i => i.Hint, "No bot yet"));

        Assert.Empty(item.FindAll("a"));
        Assert.Equal("No bot yet", item.Find("[aria-disabled]").GetAttribute("title"));
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(7, "7")]
    [InlineData(100, "99+")]
    public void A_number_is_shown_when_something_waits(int count, string? shown)
    {
        var item = Render<LynxNavItem>(p => p.Add(i => i.Title, "Chats").Add(i => i.Href, "chats").Add(i => i.Count, count));

        Assert.Equal(shown, item.FindAll(".lynx-count").SingleOrDefault()?.TextContent);
    }

    [Fact]
    public void Only_a_menu_on_the_left_folds_and_only_if_the_app_lets_it()
    {
        Assert.Single(Render<LynxNav>().FindAll("[data-lynx-fold]"));
        Assert.Empty(Render<LynxNav>(p => p.Add(n => n.Folds, false)).FindAll("[data-lynx-fold]"));
        Assert.Empty(Render<LynxNav>(p => p.Add(n => n.Side, LynxNavSide.Top)).FindAll("[data-lynx-fold]"));
    }
}
