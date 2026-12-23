using Bunit;

namespace Lynxford.Blazor.Tests;

public sealed class TabsTests : BunitContext
{
    public TabsTests() => Services.AddLynxfordBlazor();

    [Fact]
    public async Task Only_the_open_tab_exists_and_the_page_knows_its_name()
    {
        var page = Render<TabsPage>();
        Assert.NotNull(page.Find("#main"));
        Assert.Empty(page.FindAll("#files"));

        await page.FindAll("[role=tab]")[1].ClickAsync(new());

        Assert.NotNull(page.Find("#files"));
        Assert.Empty(page.FindAll("#main"));
        Assert.Equal("files", page.Instance.Active);
    }

    [Fact]
    public async Task A_page_that_only_names_the_first_tab_does_not_bring_the_user_back_to_it()
    {
        var page = Render<PlainTabsPage>();
        await page.FindAll("[role=tab]")[0].ClickAsync(new());

        page.Render(p => p.Add(x => x.Text, "changed"));

        Assert.NotNull(page.Find("#main"));
    }

    [Theory]
    [InlineData("files", "#files")]
    [InlineData("closed", "#main")]
    [InlineData("no-such-tab", "#main")]
    public void The_page_opens_a_tab_by_name_and_one_that_cannot_be_opened_gives_way_to_the_first(string name, string content) =>
        Assert.NotNull(Render<TabsPage>(p => p.Add(x => x.Active, name)).Find(content));

    [Fact]
    public void A_title_follows_the_page()
    {
        var page = Render<TabsPage>();

        page.Render(p => p.Add(x => x.Files, 7));

        Assert.Equal("7", page.Find(".lynx-tab .lynx-count").TextContent);
    }

    [Fact]
    public async Task The_pager_says_where_it_is_and_stops_at_the_end()
    {
        var page = Render<TabsPage>();
        Assert.Equal("1–10 of 25", page.Find(".lynx-pager span").TextContent);

        await page.Find("[aria-label='Next page']").ClickAsync(new());
        await page.Find("[aria-label='Next page']").ClickAsync(new());

        Assert.Equal("21–25 of 25", page.Find(".lynx-pager span").TextContent);
        Assert.True(page.Find("[aria-label='Next page']").HasAttribute("disabled"));
    }
}
