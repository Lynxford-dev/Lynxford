#pragma warning disable BL0006 // The only way to send a click that left the browser before the page changed.
#pragma warning disable ASP0006 // The columns are the same at every drawing.
using Bunit;
using Mediator;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

// What the audit of December 2026 found in the lists.
public sealed class ListEdgeTests : ComponentTest
{
    [Fact]
    public async Task Two_quick_clicks_on_next_stop_at_the_last_page()
    {
        var page = Render<PeoplePage>(p => p.Add(x => x.InMemory, true).Add(x => x.PageSize, 2));
        var next = ulong.Parse(page.FindAll(".lynx-pager button")[1].GetAttribute("blazor:onclick")!, System.Globalization.CultureInfo.InvariantCulture);

        // Both left the browser before it saw the new page.
        await Renderer.DispatchEventAsync(next, new EventFieldInfo(), new MouseEventArgs());
        await Renderer.DispatchEventAsync(next, new EventFieldInfo(), new MouseEventArgs());

        Assert.Single(page.FindAll("tbody i"));
    }

    [Fact]
    public async Task A_virtual_list_drops_an_answer_nobody_waits_for()
    {
        Func<LynxTableQuery, IQuery<Result<PagedList<Person>>>> ask = q => new ListPeople(null, q.Sort, q.Descending, q.Skip, q.Take);
        var table = Render<LynxTable<Person>>(p => p.Add(x => x.Operation, ask).Add(x => x.Key, r => r.Id).Add(x => x.Virtual, true).Add(x => x.Footer, n => $"<b>{n}</b>"));
        await table.WaitForAssertionAsync(() => Assert.Equal("3", table.Find("b").TextContent));
        People.IgnoresCancellation = true;
        People.People.Add(new(4, "Dan", 20));
        var list = table.FindComponent<Virtualize<Person>>().Instance;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            table.InvokeAsync(async () => await list.ItemsProvider!(new ItemsProviderRequest(0, 5, new CancellationToken(canceled: true)))));

        Assert.Equal("3", table.Find("b").TextContent);
    }

    [Fact]
    public void A_column_of_plain_texts_stays_when_the_table_is_drawn_again()
    {
        var table = Render<LynxTable<int>>(p => p.Add(x => x.Rows, [2, 1]).Add(x => x.Key, i => i).Add(x => x.ChildContent, b =>
        {
            foreach (var (title, place) in new[] { ("One", 0), ("Two", 1), ("Three", 2) })
            {
                b.OpenComponent<LynxColumn<int>>(place * 3);
                b.AddAttribute(place * 3 + 1, "Title", title);
                b.CloseComponent();
            }
        }));

        table.Render(p => p.Add(x => x.Dense, true));

        Assert.Equal(["One", "Two", "Three"], table.FindAll("th").Select(h => h.TextContent.Trim()));
    }

    [Fact]
    public async Task What_breaks_in_the_page_after_a_tick_is_told()
    {
        var host = Render<LynxHost>();
        var table = Render<LynxTable<int>>(p => p.Add(x => x.Rows, [1]).Add(x => x.Key, i => i).Add(x => x.SelectedChanged, _ => throw new InvalidOperationException("page")));

        await table.Find("tbody input").ChangeAsync(Typed(true));

        await host.WaitForAssertionAsync(() => Assert.Single(host.FindAll(".lynx-toast")));
    }

    [Fact]
    public void Texts_are_sorted_as_the_language_of_the_page_does()
    {
        Get<LynxTexts>().Culture = new("sv-SE");
        var table = Render<LynxTable<string>>(p => p.Add(x => x.Rows, ["Öberg", "Zorn", "Olsson"]).Add(x => x.Key, i => i).Add(x => x.SortedBy, "n").Add(x => x.ChildContent, b =>
        {
            b.OpenComponent<LynxColumn<string>>(0);
            b.AddAttribute(1, "Sort", "n");
            b.AddAttribute(2, "Value", (Func<string, object?>)(s => s));
            b.CloseComponent();
        }));

        Assert.Equal(["Olsson", "Zorn", "Öberg"], table.FindAll("tbody td").Select(c => c.TextContent.Trim()));
    }

    [Fact]
    public async Task Today_is_today_on_a_page_left_open_overnight()
    {
        var clock = new Clock { Now = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero) };
        Services.AddSingleton<TimeProvider>(clock);
        Get<LynxTexts>().TimeZone = TimeZoneInfo.Utc;
        var scheduler = Render<LynxScheduler<string>>(p => p.Add(x => x.Items, []).Add(x => x.Day, _ => default));

        clock.Now = clock.Now.AddDays(1);
        await scheduler.FindAll(".lynx-scheduler__nav button")[1].ClickAsync(new());

        Assert.Equal("2026-03-11", scheduler.Find("[data-today]").GetAttribute("data-day"));
    }

    [Fact]
    public async Task A_disabled_button_does_nothing_with_a_click_that_was_on_its_way()
    {
        var clicks = 0;
        var button = Render<LynxButton>(p => p.Add(x => x.OnClick, () => { clicks++; }));
        var click = ulong.Parse(button.Find("button").GetAttribute("blazor:onclick")!, System.Globalization.CultureInfo.InvariantCulture);
        button.Render(p => p.Add(x => x.Disabled, true));

        await Renderer.DispatchEventAsync(click, new EventFieldInfo(), new MouseEventArgs());

        Assert.Equal(0, clicks);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
