using Microsoft.EntityFrameworkCore;

namespace Lynxford.Timings;

/// <summary>
/// Reads the timings, for an administrator's page. It checks no permission: ask it from an operation that has one. The
/// last minute is not there yet.
/// </summary>
public sealed class OperationTimings
{
    private readonly Func<CancellationToken, Task<DbContext>> open;

    internal OperationTimings(Func<CancellationToken, Task<DbContext>> open) => this.open = open;

    /// <summary>
    /// Every operation sent in the hours that began from <paramref name="from"/> up to <paramref name="to"/> (UTC), the one that
    /// took the most time altogether first: that is where speeding up pays.
    /// </summary>
    public async Task<IReadOnlyList<OperationSummary>> GetSummaryAsync(DateTime from, DateTime to, CancellationToken ct)
    {
        await using var db = await OpenAsync(ct);
        var steps = await db.Set<OperationTotal>()
            .Where(t => t.Hour >= from && t.Hour < to)
            .GroupBy(t => new { t.Operation, t.Outcome, t.UpToMs })
            .Select(g => new Step(
                g.Key.Operation, g.Key.Outcome, g.Key.UpToMs, g.Sum(t => t.Calls), g.Sum(t => t.TotalMs), g.Max(t => t.MaxMs), g.Max(t => t.Hour)))
            .ToListAsync(ct);

        return steps.GroupBy(s => (s.Operation, s.Outcome))
            .OrderByDescending(g => g.Sum(s => s.TotalMs))
            .Select(g => Summarize(g.Key.Operation, g.Key.Outcome, [.. g.OrderBy(s => s.UpToMs)]))
            .ToList();
    }

    /// <summary>
    /// All operations together, period after period: for a chart. The periods are <paramref name="step"/> long, whole hours, and begin at
    /// <paramref name="from"/> (UTC, a whole hour): for days as the user knows them, give it the user's midnight. One without calls is there too.
    /// </summary>
    public async Task<IReadOnlyList<OperationPeriod>> GetPeriodsAsync(DateTime from, DateTime to, TimeSpan step, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(step, TimeSpan.FromHours(1));
        ArgumentOutOfRangeException.ThrowIfNotEqual(step.Ticks % TimeSpan.TicksPerHour, 0, nameof(step));
        ArgumentOutOfRangeException.ThrowIfNotEqual(from.Ticks % TimeSpan.TicksPerHour, 0, nameof(from));
        await using var db = await OpenAsync(ct);
        var hours = await db.Set<OperationTotal>()
            .Where(t => t.Hour >= from && t.Hour < to)
            .GroupBy(t => new { t.Hour, t.UpToMs, Broken = t.Outcome == "exception" })
            .Select(g => new
            {
                g.Key.Hour,
                g.Key.Broken,
                Step = new Step("", "", g.Key.UpToMs, g.Sum(t => t.Calls), g.Sum(t => t.TotalMs), g.Max(t => t.MaxMs), g.Key.Hour),
            })
            .ToListAsync(ct);

        var found = hours.ToLookup(h => (h.Hour - from).Ticks / step.Ticks);
        var periods = new List<OperationPeriod>();
        for (var start = from; start < to; start += step)
        {
            var period = found[periods.Count].ToList();
            var broken = period.Where(h => h.Broken).Sum(h => h.Step.Calls);
            // A fast and a broken call of one duration are two rows of one step.
            var steps = period.GroupBy(h => h.Step.UpToMs).OrderBy(g => g.Key)
                .Select(g => new Step(
                    "", "", g.Key, g.Sum(h => h.Step.Calls), g.Sum(h => h.Step.TotalMs), g.Max(h => h.Step.MaxMs), g.Max(h => h.Hour)))
                .ToList();
            var sum = steps.Count == 0 ? null : Summarize("", "", steps);
            periods.Add(new(start, sum?.Calls ?? 0, broken, sum?.AverageMs, sum?.P95Ms, sum?.MaxMs));
        }
        return periods;
    }

    /// <summary>The latest slow or broken calls from <paramref name="from"/> up to <paramref name="to"/> (UTC), newest first.</summary>
    public async Task<IReadOnlyList<OperationProblem>> GetProblemsAsync(DateTime from, DateTime to, int take, CancellationToken ct)
    {
        await using var db = await OpenAsync(ct);
        return await db.Set<OperationProblem>().AsNoTracking()
            .Where(p => p.At >= from && p.At < to)
            .OrderByDescending(p => p.At).Take(take)
            .ToListAsync(ct);
    }

    internal Task<DbContext> OpenAsync(CancellationToken ct) => open(ct);

    private static OperationSummary Summarize(string operation, string outcome, List<Step> steps)
    {
        var calls = steps.Sum(s => s.Calls);
        var rank = Math.Ceiling(calls * 0.95);
        var counted = 0L;
        // The step the 95th call of a hundred falls into; its slowest call is a real time, not the edge of the step.
        var p95 = steps.First(s => (counted += s.Calls) >= rank).MaxMs;
        return new OperationSummary(operation, outcome, calls, steps.Sum(s => s.TotalMs) / calls, p95, steps.Max(s => s.MaxMs), steps.Max(s => s.Hour));
    }

    private sealed record Step(string Operation, string Outcome, int UpToMs, long Calls, double TotalMs, double MaxMs, DateTime Hour);
}
