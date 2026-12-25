namespace Lynxford.Timings;

/// <summary>All the operations sent in one hour, day or other period.</summary>
/// <param name="From">When it began (UTC).</param>
/// <param name="Calls">How many were sent.</param>
/// <param name="Broken">How many of them ended with an exception.</param>
/// <param name="AverageMs">The average time; null when nothing was sent, here and below.</param>
/// <param name="P95Ms">95% of the calls were at least this fast. Somewhat too high at most, never too low.</param>
/// <param name="MaxMs">The slowest call.</param>
public sealed record OperationPeriod(DateTime From, long Calls, long Broken, double? AverageMs, double? P95Ms, double? MaxMs);
