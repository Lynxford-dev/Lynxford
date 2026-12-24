using Bunit;
using Lynxford.Operations;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

public sealed class LynxTableTests : BunitContext
{
    private readonly PeopleServer server = new();

    public LynxTableTests()
    {
        Services.AddMediator((Mediator.MediatorOptions o) => o.ServiceLifetime = ServiceLifetime.Scoped);
        Services.AddOperationScopes();
        Services.AddSingleton(server);
        Services.AddLynxfordBlazor();
    }

    [Fact]
    public void Dense_and_fill_are_looks_of_the_table()
    {
        var table = Render<LynxTable<int>>(p => p.Add(t => t.Rows, [1]).Add(t => t.Key, i => i).Add(t => t.Dense, true).Add(t => t.Fill, true));

        Assert.Contains("lynx-dense", table.Find(".lynx-list").ClassList);
        Assert.Contains("lynx-fill", table.Find(".lynx-list").ClassList);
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
        Assert.Equal("3 found", page.Find(".lynx-table__foot").TextContent.Trim());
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
    public void A_column_inside_another_component_is_shown_behind_the_others()
    {
        var page = Render<WrappedColumnPage>();
        Assert.Equal("Name Id Age | Ann 7 41", Table());

        // Only what the page has changed is drawn again; the column is neither lost nor doubled.
        page.Render(p => p.Add(x => x.Last, "Number"));
        Assert.Equal("Name Number Age | Ann 7 41", Table());

        page.Render(p => p.Add(x => x.WithAge, false));
        Assert.Equal("Name Number | Ann 7", Table());

        page.Render(p => p.Add(x => x.WithAge, true));
        Assert.Equal("Name Number Age | Ann 7 41", Table());

        string Table() => string.Join(" ", page.FindAll("th .lynx-table__head").Select(h => h.TextContent.Trim()))
            + " | " + string.Join(" ", page.FindAll("tbody td").Select(c => c.TextContent));
    }

    [Fact]
    public void Another_size_of_a_page_asks_again()
    {
        var page = Render<PeoplePage>(p => p.Add(x => x.PageSize, 2));
        Assert.Equal(["Ann", "Bob"], Names(page));

        page.Render(p => p.Add(x => x.PageSize, 3));

        Assert.Equal(["Ann", "Bob", "Cid"], Names(page));
    }

    [Fact]
    public async Task A_failure_on_a_later_page_is_told_and_tried_again_there()
    {
        var page = Render<PeoplePage>(p => p.Add(x => x.PageSize, 2));
        server.Failure = Failure.Business("The list is closed");
        await page.FindAll(".lynx-pager button")[^1].ClickAsync(new());
        Assert.Contains("The list is closed", page.Find("[role=alert]").TextContent, StringComparison.Ordinal);

        server.Failure = null;
        await page.Find("[role=alert] button").ClickAsync(new());

        Assert.Equal(["Cid"], Names(page));
    }

    [Fact]
    public async Task Ticks_on_rows_that_are_filtered_out_do_not_make_all_ticked()
    {
        var page = Render<PeoplePage>();
        await page.FindAll("tbody .lynx-tick")[0].ChangeAsync(new ChangeEventArgs { Value = true });

        page.Render(p => p.Add(x => x.Search, "Bob"));

        Assert.Single(page.Instance.Selected);
        Assert.False(page.Find("thead .lynx-tick").HasAttribute("checked"));
    }

    [Fact]
    public async Task While_the_first_rows_are_on_their_way_every_cell_has_a_bar()
    {
        using var busy = new SemaphoreSlim(0);
        server.Busy = busy;
        var page = Render<PeoplePage>();

        // The tick, the name, the age, the note; nothing under the actions.
        Assert.Equal(4, page.Find("tr.lynx-table__wait").QuerySelectorAll("span").Length);

        busy.Release();
        await page.WaitForAssertionAsync(() => Assert.Equal(["Ann", "Bob", "Cid"], Names(page)));
        Assert.Empty(page.FindAll(".lynx-table__wait"));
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
        Assert.Equal("1 found", page.Find(".lynx-table__foot").TextContent.Trim());
        Assert.Equal("B", page.Find("mark").TextContent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task More_rows_than_a_page_holds_are_turned_by_pages(bool inMemory)
    {
        var page = Render<PeoplePage>(p => p.Add(x => x.InMemory, inMemory).Add(x => x.PageSize, 2));
        await page.Find(".lynx-sort").ClickAsync(new());
        Assert.Equal(["Ann", "Bob"], Names(page));

        await page.FindAll(".lynx-pager button")[^1].ClickAsync(new());
        Assert.Equal(["Cid"], Names(page));

        // Another order starts from the first page.
        await page.Find(".lynx-sort").ClickAsync(new());
        Assert.Equal(["Cid", "Bob"], Names(page));
    }

    [Fact]
    public async Task The_last_page_left_without_rows_gives_way_to_the_one_before()
    {
        var page = Render<PeoplePage>(p => p.Add(x => x.PageSize, 2));
        await page.FindAll(".lynx-pager button")[^1].ClickAsync(new());
        Assert.Equal(["Cid"], Names(page));

        server.People.RemoveAll(p => p.Name == "Cid");
        await page.InvokeAsync(page.FindComponent<LynxTable<Person>>().Instance.ReloadAsync);

        Assert.Equal(["Ann", "Bob"], Names(page));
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
    public void A_funnel_says_what_it_filters_and_shows_that_it_does()
    {
        var filter = Render<LynxFilter<int>>(p => p.Add(x => x.Label, "Status").Add(x => x.Compact, true).Add(x => x.Options, [new(1, "New")]));
        Assert.Equal("Filter: Status", filter.Find("button").GetAttribute("aria-label"));
        Assert.Empty(filter.FindAll(".lynx-funnel--on"));

        filter.Render(p => p.Add(x => x.Selected, [1]));
        Assert.Single(filter.FindAll(".lynx-funnel--on"));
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
