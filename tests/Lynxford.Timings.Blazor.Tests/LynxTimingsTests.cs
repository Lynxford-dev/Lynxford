using Bunit;

namespace Lynxford.Timings.Blazor.Tests;

public sealed class LynxTimingsTests : PageTest
{
    private static readonly DateTime Evening = new(2026, 12, 24, 16, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void The_hint_of_an_hour_names_its_day_and_what_broke()
    {
        Report = new([new(Evening, 5635, 3, 40, 75, 900)], [], []);

        var bar = Render<LynxTimings>().FindAll(".lynx-chart")[1];

        Assert.Contains("24 грудня, 18:00", bar.TextContent, StringComparison.Ordinal);
        Assert.Contains("broken: 3", bar.TextContent, StringComparison.Ordinal);
        Assert.Equal("18:00", bar.QuerySelector(".lynx-chart__label")!.TextContent);
    }

    [Fact]
    public async Task Another_period_is_asked_for_and_shown_by_days()
    {
        Report = new([new(new(2026, 12, 23, 22, 0, 0), 10, 0, 40, 75, 90)], [], []);
        var page = Render<LynxTimings>();

        await page.FindAll(".lynx-timings__bar input[type=radio]")[1].ChangeAsync(new() { Value = "on" });

        Assert.Equal([1, 7], Asked);
        Assert.Contains("четвер, 24 грудня", page.Markup, StringComparison.Ordinal);
        Assert.Equal("24.12", page.Find(".lynx-chart__label").TextContent);
    }

    [Fact]
    public void An_operation_counts_with_all_its_outcomes_where_the_time_goes()
    {
        Report = new([], [Ended("GetReport", "ok", 1, 100), Ended("SaveClient", "ok", 2, 40), Ended("SaveClient", "Conflict", 2, 30)], []);

        var ranking = Render<LynxTimings>().Find(".lynx-ranking").TextContent;

        Assert.True(ranking.IndexOf("SaveClient", StringComparison.Ordinal) < ranking.IndexOf("GetReport", StringComparison.Ordinal));
        Assert.Contains("140 ms", ranking, StringComparison.Ordinal);
    }

    [Fact]
    public void The_table_says_when_an_operation_last_ended_so()
    {
        Report = new([], [Ended("GetReport", "exception", 1, 100)], [new(Evening.AddMinutes(50), "GetReport", "exception", 100, "TimeoutException", null)]);

        var row = Render<LynxTimings>().FindAll(".lynx-timings__table")[1].QuerySelector("tbody tr")!;

        // 20 hours and 40 minutes ago by the call itself; by its hour alone it would be 21.
        Assert.EndsWith("20 h ago", row.TextContent.Trim(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_app_names_the_users_and_an_id_it_does_not_know_stays_an_id()
    {
        Report = new([], [], [Slow("1"), Slow("2"), Slow("1"), Slow(null)]);
        IReadOnlyList<string> asked = [];

        var page = Render<LynxTimings>(p => p.Add(t => t.UserNames, ids =>
        {
            asked = ids;
            return Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string> { ["1"] = "ann@example.com" });
        }));

        Assert.Equal(["1", "2"], asked);
        Assert.Equal(["ann@example.com", "2", "ann@example.com", "—"], page.FindAll(".lynx-timings__table tbody td:last-child").Select(c => c.TextContent));
    }

    [Fact]
    public void Without_the_permission_nothing_is_read()
    {
        Denied.Add(TimingsPermissions.Read);

        Assert.Empty(Render<LynxTimings>().FindAll(".lynx-timings__panel"));
        Assert.Empty(Asked);
    }

    private static OperationSummary Ended(string operation, string outcome, long calls, double ms) =>
        new(operation, outcome, calls, ms, ms, ms, Evening);

    private static OperationProblem Slow(string? user) => new(Evening, "GetReport", "ok", 900, null, user);
}
