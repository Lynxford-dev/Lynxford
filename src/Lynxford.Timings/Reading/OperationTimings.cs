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
                g.Key.Operation, g.Key.Outcome, g.Key.UpToMs, g.Sum(t => t.Calls), g.Sum(t => t.TotalMs), g.Max(t => t.MaxMs)))
            .ToListAsync(ct);

        return steps.GroupBy(s => (s.Operation, s.Outcome))
            .OrderByDescending(g => g.Sum(s => s.TotalMs))
            .Select(g => Summarize(g.Key.Operation, g.Key.Outcome, [.. g.OrderBy(s => s.UpToMs)]))
            .ToList();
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
        return new OperationSummary(operation, outcome, calls, steps.Sum(s => s.TotalMs) / calls, p95, steps.Max(s => s.MaxMs));
    }

    private sealed record Step(string Operation, string Outcome, int UpToMs, long Calls, double TotalMs, double MaxMs);
}
