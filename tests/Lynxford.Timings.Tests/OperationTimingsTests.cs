using Lynxford.Data.Tests;

namespace Lynxford.Timings.Tests;

public sealed class OperationTimingsTests
{
    [Fact]
    public async Task Calls_of_one_hour_add_up_over_several_writes()
    {
        await using var app = await TestApp.CreateAsync();

        await app.CallAsync("GetClients", 40);
        await app.CallAsync("GetClients", 60);
        await app.Writer.SaveAsync(default);
        await app.CallAsync("GetClients", 50);
        await app.Writer.SaveAsync(default);

        Assert.Equal(new OperationSummary("GetClients", "ok", 3, 50, 60, 60, TestApp.Start.Date.AddHours(9)), Assert.Single(await app.SummaryAsync()));
    }

    [Fact]
    public async Task Ninety_five_percent_leaves_out_the_rare_slow_call()
    {
        await using var app = await TestApp.CreateAsync();

        for (var i = 0; i < 19; i++) await app.CallAsync("GetClients", 42);
        await app.CallAsync("GetClients", 4000);
        await app.Writer.SaveAsync(default);

        var clients = Assert.Single(await app.SummaryAsync());
        Assert.Equal(42, clients.P95Ms);
        Assert.Equal(4000, clients.MaxMs);
    }

    [Fact]
    public async Task Outcomes_are_counted_apart_and_the_most_expensive_operation_comes_first()
    {
        await using var app = await TestApp.CreateAsync();

        await app.CallAsync("SaveClient", 10);
        await app.CallAsync("SaveClient", 3, outcome: "Conflict");
        await app.CallAsync("GetReport", 400);
        await app.Writer.SaveAsync(default);

        Assert.Equal(
            [("GetReport", "ok"), ("SaveClient", "ok"), ("SaveClient", "Conflict")],
            (await app.SummaryAsync()).Select(s => (s.Operation, s.Outcome)));
    }

    [Fact]
    public async Task A_period_leaves_out_the_hours_before_it()
    {
        await using var app = await TestApp.CreateAsync();

        await app.CallAsync("GetClients", 40);
        app.Time.Now = TestApp.Start.AddHours(1);
        await app.CallAsync("GetClients", 50);
        await app.Writer.SaveAsync(default);

        Assert.Equal(1, Assert.Single(await app.SummaryAsync(from: TestApp.Start.Date.AddHours(10))).Calls);
    }

    [Fact]
    public async Task A_summary_says_in_which_hour_an_operation_last_broke()
    {
        await using var app = await TestApp.CreateAsync();

        await app.CallAsync("SaveClient", 5, outcome: "exception", error: "System.TimeoutException");
        app.Time.Now = TestApp.Start.AddHours(1);
        await app.CallAsync("SaveClient", 7, outcome: "exception", error: "System.TimeoutException");
        app.Time.Now = TestApp.Start.AddHours(4);
        await app.CallAsync("SaveClient", 5);
        await app.Writer.SaveAsync(default);

        var summary = await app.SummaryAsync();
        Assert.Equal(TestApp.Start.Date.AddHours(10), summary.Single(s => s.Outcome == "exception").LastHour);
        Assert.Equal(TestApp.Start.Date.AddHours(13), summary.Single(s => s.Outcome == "ok").LastHour);
    }

    [Fact]
    public async Task Periods_follow_one_another_and_an_empty_one_has_no_duration()
    {
        await using var app = await TestApp.CreateAsync();

        await app.CallAsync("GetClients", 40);
        await app.CallAsync("SaveClient", 60, outcome: "exception", error: "System.TimeoutException");
        app.Time.Now = TestApp.Start.AddHours(1);
        await app.CallAsync("GetClients", 200);
        app.Time.Now = TestApp.Start.AddHours(5);
        await app.CallAsync("GetClients", 10);
        await app.Writer.SaveAsync(default);

        var from = TestApp.Start.Date.AddHours(9);
        Assert.Equal(
        [
            new(from, 3, 1, 100, 200, 200),
            new(from.AddHours(2), 0, 0, null, null, null),
            new(from.AddHours(4), 1, 0, 10, 10, 10),
        ], await app.PeriodsAsync(from, from.AddHours(6), TimeSpan.FromHours(2)));
    }

    [Fact]
    public async Task Only_slow_and_broken_calls_are_kept_one_by_one_with_their_user()
    {
        await using var app = await TestApp.CreateAsync();

        await app.CallAsync("GetClients", 40);
        await app.CallAsync("SaveClient", 5, outcome: "Conflict");
        await app.CallAsync("GetReport", 2500, slow: true);
        app.Time.Now = TestApp.Start.AddSeconds(1);
        await app.CallAsync("SaveClient", 7, outcome: "exception", error: "System.TimeoutException");
        await app.Writer.SaveAsync(default);

        var user = TestApp.User.ToString();
        Assert.Equal(
        [
            new(TestApp.Start.AddSeconds(1), "SaveClient", "exception", 7, "System.TimeoutException", user),
            new(TestApp.Start, "GetReport", "ok", 2500, null, user),
        ], await app.ProblemsAsync());
    }

    [Fact]
    public async Task An_operation_that_breaks_all_the_time_does_not_fill_the_table_but_every_call_counts()
    {
        await using var app = await TestApp.CreateAsync();

        for (var i = 0; i < 100; i++) await app.CallAsync("SaveClient", 5, outcome: "exception", error: "System.TimeoutException");
        await app.CallAsync("GetReport", 2500, slow: true);
        await app.Writer.SaveAsync(default);

        var problems = await app.ProblemsAsync();
        Assert.Equal(20, problems.Count(p => p.Operation == "SaveClient"));
        Assert.Single(problems, p => p.Operation == "GetReport");
        Assert.Equal(100, (await app.SummaryAsync()).Single(s => s.Operation == "SaveClient").Calls);
    }

    [Fact]
    public async Task The_limit_of_kept_problems_is_for_an_hour_not_for_a_write()
    {
        await using var app = await TestApp.CreateAsync();

        for (var minute = 0; minute < 3; minute++)
        {
            for (var i = 0; i < 15; i++) await app.CallAsync("SaveClient", 5, outcome: "exception", error: "System.TimeoutException");
            await app.Writer.SaveAsync(default);
        }

        Assert.Equal(20, (await app.ProblemsAsync()).Count);
    }

    [Fact]
    public async Task A_user_who_cannot_be_read_does_not_break_the_operation()
    {
        await using var app = await TestApp.CreateAsync();
        app.CurrentUser.IsGone = true;

        await app.CallAsync("GetReport", 2500, slow: true);
        app.CurrentUser.IsGone = false; // the save asks for the user too
        await app.Writer.SaveAsync(default);

        Assert.Null(Assert.Single(await app.ProblemsAsync()).UserId);
    }

    [Fact]
    public void A_user_id_longer_than_its_column_is_cut_and_does_not_stop_the_rest()
    {
        var buffer = new TimingsBuffer(TimeProvider.System);

        buffer.Add(new("GetReport", "ok", TimeSpan.FromSeconds(3), IsSlow: true, null), new string('u', 80));

        Assert.Equal(50, Assert.Single(buffer.Take().Problems).UserId!.Length);
    }

    [Fact]
    public async Task What_the_database_did_not_take_is_written_when_it_is_back()
    {
        await using var app = TestApp.Offline(await SqlServer.NewDatabaseAsync());

        await app.CallAsync("GetReport", 2500, slow: true);
        await app.Writer.SaveAsync(default);
        await app.CreateTablesAsync();
        await app.CallAsync("GetReport", 2500, slow: true);
        await app.Writer.SaveAsync(default);

        Assert.Equal(2, Assert.Single(await app.SummaryAsync()).Calls);
        Assert.Equal(2, (await app.ProblemsAsync()).Count);
    }

    [Fact]
    public async Task Two_servers_writing_at_once_share_the_totals()
    {
        var connection = await SqlServer.NewDatabaseAsync();
        await using var one = await TestApp.OnAsync(connection);
        await using var two = await TestApp.OnAsync(connection);

        for (var i = 0; i < 10; i++)
        {
            // A new hour every time, so both servers insert the same row.
            one.Time.Now = two.Time.Now = TestApp.Start.AddHours(i);
            await one.CallAsync("GetClients", 40);
            await two.CallAsync("GetClients", 40);
            await Task.WhenAll(one.Writer.SaveAsync(default), two.Writer.SaveAsync(default));
        }

        await one.Writer.SaveAsync(default);
        await two.Writer.SaveAsync(default);
        Assert.Equal(20, Assert.Single(await one.SummaryAsync()).Calls);
    }

    [Fact]
    public async Task Old_numbers_are_deleted_problems_sooner_than_totals()
    {
        await using var app = await TestApp.CreateAsync();
        await app.CallAsync("GetReport", 2500, slow: true);
        await app.Writer.SaveAsync(default);

        app.Time.Now = TestApp.Start.AddDays(31);
        await app.Writer.SaveAsync(default);
        Assert.Empty(await app.ProblemsAsync());
        Assert.Single(await app.SummaryAsync());

        app.Time.Now = TestApp.Start.AddDays(91);
        await app.Writer.SaveAsync(default);
        Assert.Empty(await app.SummaryAsync());
    }

    [Fact]
    public async Task Stopping_the_app_writes_what_was_collected()
    {
        await using var app = await TestApp.CreateAsync();
        await app.Writer.StartAsync(default);
        await app.Writer.StopAsync(default);
        // A job server that stops after it finishes its work now.
        await app.CallAsync("GetClients", 40);

        await app.Writer.StoppedAsync(default);

        Assert.Single(await app.SummaryAsync());
    }

    [Fact]
    public async Task A_context_without_the_tables_stops_the_app_at_startup()
    {
        await using var app = await TestApp.CreateAsync(withTables: false);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => app.Writer.StartAsync(default));

        Assert.Contains("ApplyLynxfordTimings", error.Message, StringComparison.Ordinal);
    }
}
