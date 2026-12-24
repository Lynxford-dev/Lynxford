using System.Globalization;
using Bunit;
using Lynxford.Operations;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

internal sealed record Shift(int Id, DateOnly Day, TimeOnly? Time = null);

internal sealed record ListShifts(DateOnly From, DateOnly To, int Filter) : IReadOperation<Result<IReadOnlyList<Shift>>>
{
    public static string Permission => "shifts.read";

    internal sealed class Handler(ShiftServer server) : IQueryHandler<ListShifts, Result<IReadOnlyList<Shift>>>
    {
        public ValueTask<Result<IReadOnlyList<Shift>>> Handle(ListShifts query, CancellationToken cancellationToken)
        {
            server.Asked.Add(query);
            return ValueTask.FromResult<Result<IReadOnlyList<Shift>>>(server.Shifts.Where(v => v.Day >= query.From && v.Day <= query.To).ToList());
        }
    }
}

internal sealed class ShiftServer
{
    public List<Shift> Shifts { get; } = [];
    public List<ListShifts> Asked { get; } = [];
}

/// <summary>February 2026 begins on a Sunday; the 2nd is a Monday. Weeks begin on Monday here.</summary>
public sealed class LynxSchedulerTests : BunitContext
{
    private static readonly DateOnly Monday = new(2026, 2, 2);
    private readonly CultureInfo before = CultureInfo.CurrentCulture;
    private readonly ShiftServer server = new();
    private readonly List<(int, DateOnly, TimeOnly?)> moved = [];

    public LynxSchedulerTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-GB");
        Services.AddMediator((MediatorOptions o) => o.ServiceLifetime = ServiceLifetime.Scoped);
        Services.AddOperationScopes();
        Services.AddSingleton(server);
        Services.AddLynxfordBlazor();
    }

    protected override void Dispose(bool disposing)
    {
        CultureInfo.CurrentCulture = before;
        base.Dispose(disposing);
    }

    [Fact]
    public void A_month_is_shown_in_whole_weeks()
    {
        var page = Show([]);

        Assert.Equal("February 2026", Title(page));
        Assert.Equal(35, page.FindAll("td").Count);
        Assert.Equal("2026-01-26", page.Find("td").GetAttribute("data-day"));
    }

    [Fact]
    public async Task Without_weekends_five_days_are_left_and_the_button_says_what_is_hidden()
    {
        var page = Show([new(1, new(2026, 2, 7)), new(2, Monday)], p => p.Add(x => x.Weekends, false));

        // The week of 26 January has only a Sunday in February: it is not drawn.
        Assert.Equal("2026-02-02", page.Find("td").GetAttribute("data-day"));
        Assert.Equal(20, page.FindAll("td").Count);
        Assert.Equal("Weekends · 1", page.Find(".lynx-check").TextContent.Trim());

        await page.Find("[role=switch]").ChangeAsync(new() { Value = true });
        Assert.Equal(35, page.FindAll("td").Count);
        Assert.Equal(2, page.FindAll(".lynx-event").Count);
        Assert.Equal("Weekends", page.Find(".lynx-check").TextContent.Trim());
    }

    [Fact]
    public async Task A_day_steps_over_a_hidden_weekend()
    {
        var page = Show([], p => p.Add(x => x.Weekends, false).Add(x => x.View, LynxSchedulerView.Day), new(2026, 2, 6));

        await page.Find("[aria-label=Later]").ClickAsync(new());

        Assert.Equal("Monday 9 February 2026", Title(page).Replace(",", "", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("en-GB", "2 – 8 February 2026")]
    [InlineData("en-US", "February 1 – February 7 2026")]
    public void A_week_is_named_by_its_first_and_last_day(string culture, string title)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

        Assert.Equal(title, Title(Show([], p => p.Add(x => x.View, LynxSchedulerView.Week))));
    }

    [Fact]
    public void An_app_on_the_invariant_culture_names_the_language_itself()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Services.GetRequiredService<LynxTexts>().Culture = CultureInfo.GetCultureInfo("uk-UA");

        var page = Show([], p => p.Add(x => x.View, LynxSchedulerView.Month));

        Assert.StartsWith("Лютий", Title(page), StringComparison.Ordinal);
        Assert.Equal("пн", page.Find("thead th").TextContent.Trim());
    }

    [Fact]
    public async Task A_full_day_of_a_month_unfolds()
    {
        var page = Show([.. Enumerable.Range(1, 7).Select(i => new Shift(i, Monday))]);
        Assert.Equal(4, page.FindAll(".lynx-event").Count);
        Assert.Equal("+3 more", page.Find(".lynx-slot__more").TextContent);

        await page.Find(".lynx-slot__more").ClickAsync(new());

        Assert.Equal(7, page.FindAll(".lynx-event").Count);
    }

    [Fact]
    public void A_task_out_of_the_usual_hours_adds_its_own()
    {
        var page = Show([new(1, Monday, new(6, 30)), new(2, Monday)], p => p.Add(x => x.View, LynxSchedulerView.Week));

        var rows = page.FindAll("tbody th").Select(t => t.TextContent).ToList();
        Assert.Equal(("All day", "06:00", "19:00"), (rows[0], rows[1], rows[^1]));
        Assert.Equal("06:30", page.FindAll("tbody tr")[1].QuerySelector("time")!.TextContent);
        Assert.Single(page.FindAll("tbody tr")[0].QuerySelectorAll(".lynx-event"));
    }

    [Fact]
    public async Task A_task_dropped_on_another_day_of_a_month_keeps_its_hour()
    {
        var page = Show([new(1, Monday, new(9, 30))]);

        await page.Find(".lynx-event").DragStartAsync(new());
        await page.Find("[data-day='2026-02-04']").DropAsync(new());

        Assert.Equal([(1, new DateOnly(2026, 2, 4), new TimeOnly(9, 30))], moved);
    }

    [Fact]
    public async Task A_task_dropped_on_an_hour_gets_it_and_one_that_may_not_move_stays()
    {
        var page = Show([new(1, Monday, new(9, 30)), new(2, Monday)], p => p.Add(x => x.View, LynxSchedulerView.Week).Add(x => x.CanMove, v => v.Id == 1));

        await DragAsync(".lynx-event[draggable=true]", row: 5);
        await DragAsync(".lynx-event[draggable=false]", row: 5);
        // Half past nine is already there.
        await DragAsync(".lynx-event[draggable=true]", row: 2);

        // The first row is the whole day, the second 8:00.
        Assert.Equal([(1, Monday, new TimeOnly(12, 0))], moved);

        async Task DragAsync(string what, int row)
        {
            await page.Find(what).DragStartAsync(new());
            await page.FindAll("tbody tr")[row].QuerySelector("td")!.DropAsync(new());
            await page.Find(what).DragEndAsync(new());
        }
    }

    [Fact]
    public async Task The_operation_is_asked_for_the_days_in_sight_and_again_when_a_filter_changes()
    {
        server.Shifts.Add(new(1, Monday));
        var filter = 0;
        var page = Render<LynxScheduler<Shift>>(p => p
            .Add(x => x.Operation, q => new ListShifts(q.From, q.To, filter))
            .Add(x => x.Day, v => v.Day)
            .Add(x => x.Date, Monday));
        await page.WaitForElementAsync(".lynx-event");

        await page.Find("[aria-label=Later]").ClickAsync(new());
        filter = 7;
        page.Render();

        Assert.Equal(
            [new(new(2026, 1, 26), new(2026, 3, 1), 0), new(new(2026, 2, 23), new(2026, 4, 5), 0), new(new(2026, 2, 23), new(2026, 4, 5), 7)],
            server.Asked);
    }

    [Fact]
    public async Task The_page_hears_of_every_day_the_scheduler_goes_to()
    {
        DateOnly? date = null;
        var today = DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);
        var first = new DateOnly(today.Year, today.Month, 1);
        var page = Show([], p => p.Add(x => x.DateChanged, d => date = d), first);

        // The week of today, unless today is where the page already stands.
        await page.FindAll(".lynx-choice input")[1].ChangeAsync(new() { Value = "on" });

        Assert.Equal(today, date ?? first);
    }

    private static string Title(IRenderedComponent<LynxScheduler<Shift>> page) => page.Find(".lynx-scheduler__title").TextContent;

    private IRenderedComponent<LynxScheduler<Shift>> Show(Shift[] shifts, Action<ComponentParameterCollectionBuilder<LynxScheduler<Shift>>>? more = null, DateOnly? date = null) =>
        Render<LynxScheduler<Shift>>(p =>
        {
            p.Add(x => x.Items, shifts)
                .Add(x => x.Day, v => v.Day)
                .Add(x => x.Time, v => v.Time)
                .Add(x => x.Date, date ?? Monday)
                .Add(x => x.OnMoved, m => moved.Add((m.Item.Id, m.Day, m.Time)));
            more?.Invoke(p);
        });
}
