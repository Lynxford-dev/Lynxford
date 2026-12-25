namespace Lynxford.Timings;

/// <summary>One operation over a period, separately for each way it ended.</summary>
/// <param name="Operation">The operation's type name.</param>
/// <param name="Outcome"><c>ok</c>, a failure kind, <c>cancelled</c> or <c>exception</c>.</param>
/// <param name="Calls">How many times it was sent.</param>
/// <param name="AverageMs">The average time.</param>
/// <param name="P95Ms">95% of the calls were at least this fast. Counted in steps, so it may be somewhat too high, never too low.</param>
/// <param name="MaxMs">The slowest call.</param>
/// <param name="LastHour">The hour (UTC) in which it last ended this way: whether something breaks now or broke long ago.</param>
public sealed record OperationSummary(
    string Operation, string Outcome, long Calls, double AverageMs, double P95Ms, double MaxMs, DateTime LastHour);
