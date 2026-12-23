using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Lynxford.Operations;

/// <summary>
/// Where operations report: an <see cref="ActivitySource"/> and a <see cref="Meter"/>, both named <see cref="Name"/>.
/// They go nowhere until the app adds that name to OpenTelemetry's tracing and metrics.
/// </summary>
public static class OperationTelemetry
{
    /// <summary>The name of the activity source and the meter.</summary>
    public const string Name = "Lynxford.Operations";

    internal static readonly ActivitySource Source = new(Name);

    internal static readonly Meter Meter = new(Name);

    // Tagged with the operation's type name and its outcome: "ok", a failure kind, "cancelled" or "exception".
    internal static readonly Histogram<double> Duration =
        Meter.CreateHistogram<double>("app.operation.duration", "ms", "How long a user action took.");

    private static readonly long Started = Stopwatch.GetTimestamp();

    private static int calls;

    /// <summary>
    /// How slow a call may be before it is logged: 2 000 ms while JIT and caches warm up (the first 60 s or the first
    /// 50 calls), 500 ms after.
    /// </summary>
    internal static TimeSpan SlowThreshold()
    {
        var warmingUp = Interlocked.Increment(ref calls) <= 50 || Stopwatch.GetElapsedTime(Started) < TimeSpan.FromSeconds(60);
        return TimeSpan.FromMilliseconds(warmingUp ? 2000 : 500);
    }
}
