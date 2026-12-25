namespace Lynxford.Timings.Blazor.Tests;

public sealed class GetTimingsTests
{
    [Theory]
    [InlineData(1, "Europe/Helsinki", "2026-12-24T14:00")]      // 24 hours, the current one is the last
    [InlineData(7, "Europe/Helsinki", "2026-12-18T22:00")]      // midnight in Helsinki, the 19th
    [InlineData(7, "Asia/Kolkata", "2026-12-18T18:00")]     // midnight is 18:30, and the totals are kept by whole hours
    public void The_period_begins_at_the_users_midnight(int days, string zone, string from) => Assert.Equal(
        DateTime.Parse(from, null),
        GetTimings.From(days, new(2026, 12, 25, 13, 30, 0, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById(zone)));

    [Fact]
    public void A_midnight_the_clocks_jump_over_does_not_break_it() => Assert.Equal(
        new DateTime(2026, 4, 23, 22, 0, 0),
        GetTimings.From(7, new(2026, 4, 30, 12, 0, 0, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo")));
}
