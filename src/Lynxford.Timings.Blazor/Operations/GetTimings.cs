using Lynxford.Operations;

namespace Lynxford.Timings.Blazor;

/// <summary>The timings of the last 24 hours (1) hour by hour, or of so many whole days with today as the last.</summary>
public sealed record GetTimings(int Days) : IReadOperation<Result<TimingsReport>>
{
    /// <inheritdoc />
    public static string Permission => TimingsPermissions.Read;

    internal static DateTime From(int days, DateTime now, TimeZoneInfo zone)
    {
        if (days == 1) return now.Date.AddHours(now.Hour - 23);
        var midnight = DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(now, zone).Date.AddDays(1 - days), DateTimeKind.Unspecified);
        // In some countries the clocks jump over midnight itself.
        if (zone.IsInvalidTime(midnight)) midnight = midnight.AddHours(1);
        var from = TimeZoneInfo.ConvertTimeToUtc(midnight, zone);
        // The totals are kept by whole hours; in India midnight is half past one of them.
        return from.Date.AddHours(from.Hour);
    }
}
