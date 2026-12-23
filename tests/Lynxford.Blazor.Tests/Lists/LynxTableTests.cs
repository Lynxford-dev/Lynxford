using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

public sealed class LynxTableTests : BunitContext
{
    private readonly PeopleServer server = new();

    public LynxTableTests()
    {
        Services.AddMediator((Mediator.MediatorOptions o) => o.ServiceLifetime = ServiceLifetime.Scoped);
        Services.AddSingleton(server);
        Services.AddLynxfordBlazor();
    }

    [Fact]
    public async Task Rows_in_memory_are_sorted_by_a_click_on_the_header()
    {
        var page = Render<PeoplePage>(p => p.Add(x => x.InMemory, true));
        Assert.Equal(["Cid", "Ann", "Bob"], Names(page));

        await page.FindAll(".lynx-sort")[1].ClickAsync(new());
        Assert.Equal(["Bob", "Cid", "Ann"], Names(page));
        Assert.Equal("ascending", page.FindAll("th")[2].GetAttribute("aria-sort"));

        await page.FindAll(".lynx-sort")[1].ClickAsync(new());
        Assert.Equal(["Ann", "Cid", "Bob"], Names(page));
        Assert.Equal("3 found", page.Find(".lynx-table__foot").TextContent);
    }

    [Fact]
    public void Columns_follow_the_page_in_their_order()
    {
        var page = Render<PeoplePage>(p => p.Add(x => x.InMemory, true).Add(x => x.WithAge, false));
        Assert.Equal(["Name", "Note"], Titles());

        page.Render(p => p.Add(x => x.WithAge, true).Add(x => x.Prefix, "N"));

        Assert.Equal(["Name", "Age", "Note"], Titles());
        Assert.Equal("N1", page.Find("i").TextContent);

        IEnumerable<string> Titles() => page.FindAll("th .lynx-table__head").Select(h => h.TextContent.Trim());
    }

    [Fact]
    public async Task Rows_of_an_operation_are_asked_for_again_when_a_filter_or_the_order_changes()
    {
        var page = Render<PeoplePage>();
        Assert.Equal(["Ann", "Bob", "Cid"], Names(page));
        var before = server.Asked.Count;

        page.Render();
        Assert.Equal(before, server.Asked.Count);

        await page.Find(".lynx-sort").ClickAsync(new());
        await page.Find(".lynx-sort").ClickAsync(new());
        Assert.Equal(("name", true), (server.Asked[^1].Sort, server.Asked[^1].Descending));
        Assert.Equal(["Cid", "Bob", "Ann"], Names(page));

        page.Render(p => p.Add(x => x.Search, "B"));
        Assert.Equal(["Bob"], Names(page));
        Assert.Equal("1 found", page.Find(".lynx-table__foot").TextContent);
    }

    [Fact]
    public async Task A_failure_stands_in_the_table_and_can_be_tried_again()
    {
        server.Failure = Failure.Business("The list is closed");
        var page = Render<PeoplePage>();
        Assert.Contains("The list is closed", page.Find("[role=alert]").TextContent, StringComparison.Ordinal);

        server.Failure = null;
        await page.Find("[role=alert] button").ClickAsync(new());

        Assert.Equal(["Ann", "Bob", "Cid"], Names(page));
    }

    [Fact]
    public async Task Ticks_choose_rows_and_the_one_above_chooses_all()
    {
        var page = Render<PeoplePage>();

        await page.FindAll("tbody .lynx-tick")[1].ChangeAsync(new ChangeEventArgs { Value = true });
        Assert.Equal(["Bob"], page.Instance.Selected.Select(p => p.Name));
        Assert.Equal("true", page.FindAll("tbody tr[data-lynx-row]")[1].GetAttribute("aria-selected"));

        await page.Find("thead .lynx-tick").ChangeAsync(new ChangeEventArgs { Value = true });
        Assert.Equal(3, page.Instance.Selected.Count);
        Assert.Null(page.Instance.Opened);

        await page.Find("thead .lynx-tick").ChangeAsync(new ChangeEventArgs { Value = false });
        Assert.Empty(page.Instance.Selected);
    }

    [Fact]
    public async Task A_click_opens_the_row_and_a_button_in_it_does_not()
    {
        var page = Render<PeoplePage>(p => p.Add(x => x.InMemory, true));

        await page.Find(".act").ClickAsync(new());
        Assert.Equal(1, page.Instance.Acted?.Id);
        Assert.Null(page.Instance.Opened);

        await page.FindAll("tbody tr")[1].ClickAsync(new());
        Assert.Equal(2, page.Instance.Opened?.Id);
    }

    [Fact]
    public void An_empty_table_says_so()
    {
        server.People.Clear();
        Assert.Equal("Nothing found", Render<PeoplePage>(p => p.Add(x => x.InMemory, true)).Find("tbody td").TextContent);
        Assert.Equal("Nothing found", Render<PeoplePage>().Find("tbody td").TextContent);
    }

    private static IEnumerable<string> Names(IRenderedComponent<PeoplePage> page) =>
        page.FindAll("tbody tr[data-lynx-row] td:nth-child(2)").Select(c => c.TextContent);
}
