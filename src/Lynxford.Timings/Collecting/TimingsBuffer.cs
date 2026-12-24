using Lynxford.Operations;

namespace Lynxford.Timings;

// What happened since the last write, in memory: a call costs an addition, not a trip to the database.
internal sealed class TimingsBuffer(TimeProvider time)
{
    public const int LongestName = 200;
    public const int LongestUserId = 50;

    // An operation that breaks on every click must not fill the table; the totals still count every call. Per hour.
    private const int ProblemsPerOperation = 20;

    // The upper edges of the steps a duration is counted in.
    private static readonly int[] Steps =
        [5, 10, 20, 35, 50, 75, 100, 150, 200, 300, 500, 750, 1000, 1500, 2000, 3000, 5000, 10_000, 30_000, int.MaxValue];

    private readonly Lock gate = new();
    private Dictionary<(DateTime Hour, string Operation, string Outcome, int UpToMs), OperationTotal> totals = [];
    private List<OperationProblem> problems = [];
    private readonly Dictionary<string, int> kept = [];
    private DateTime keptIn;

    public static bool IsProblem(OperationCall call) => call.IsSlow || call.ErrorType is not null;

    public void Add(OperationCall call, string? userId)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var operation = Cut(call.Operation, LongestName);
        var ms = call.Elapsed.TotalMilliseconds;
        var total = new OperationTotal
        {
            Hour = now.Date.AddHours(now.Hour),
            Operation = operation,
            Outcome = call.Outcome,
            UpToMs = Steps.First(step => ms <= step),
            Calls = 1,
            TotalMs = ms,
            MaxMs = ms,
        };

        lock (gate)
        {
            Merge(total);
            if (IsProblem(call) && MayKeep(operation, total.Hour))
                problems.Add(new OperationProblem(
                    now, operation, call.Outcome, (long)ms, call.ErrorType is { } type ? Cut(type, LongestName) : null, userId is null ? null : Cut(userId, LongestUserId)));
        }
    }

    // Everything collected so far; the buffer starts again from empty.
    public (IReadOnlyList<OperationTotal> Totals, IReadOnlyList<OperationProblem> Problems) Take()
    {
        lock (gate)
        {
            var taken = (totals.Values.ToList(), problems);
            totals = [];
            problems = [];
            return taken;
        }
    }

    // What could not be written waits for the next try.
    public void PutBack(IEnumerable<OperationTotal> unsavedTotals, IEnumerable<OperationProblem> unsavedProblems)
    {
        lock (gate)
        {
            foreach (var total in unsavedTotals) Merge(total);
            problems.InsertRange(0, unsavedProblems);
        }
    }

    private bool MayKeep(string operation, DateTime hour)
    {
        if (keptIn != hour) kept.Clear();
        keptIn = hour;
        return (kept[operation] = kept.GetValueOrDefault(operation) + 1) <= ProblemsPerOperation;
    }

    private void Merge(OperationTotal added)
    {
        var key = (added.Hour, added.Operation, added.Outcome, added.UpToMs);
        if (!totals.TryGetValue(key, out var total))
        {
            totals.Add(key, added);
            return;
        }

        total.Calls += added.Calls;
        total.TotalMs += added.TotalMs;
        total.MaxMs = Math.Max(total.MaxMs, added.MaxMs);
    }

    // One text too long for its column would stop everything collected with it from being written, now and every minute after.
    private static string Cut(string text, int longest) => text.Length <= longest ? text : text[..longest];
}
