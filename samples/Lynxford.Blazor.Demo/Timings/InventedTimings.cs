using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Blazor.Demo.Timings;

// Thirty days of an invented site, written past the package: an app never does this, its operations are timed by themselves.
internal static class InventedTimings
{
    public const string Ann = "0b0e6a4e-3c0f-4a51-8d0e-7a4c1f0f3f11";

    private static readonly (string Name, int Ms, int Calls)[] Operations =
        [("FindRepairs", 60, 90), ("GetRepair", 25, 140), ("SaveRepair", 110, 30), ("PrintReport", 850, 4)];

    [SuppressMessage("Security", "CA5394", Justification = "Invented numbers for a chart, the same at every start.")]
    public static async Task WriteAsync(DbContext db, DateTime now)
    {
        var random = new Random(7);
        await using var transaction = await db.Database.BeginTransactionAsync();
        for (var hour = now.Date.AddHours(now.Hour).AddDays(-30); hour < now; hour = hour.AddHours(1))
        {
            // Nobody works at night.
            if (hour.Hour is < 6 or > 18) continue;
            foreach (var (name, usual, often) in Operations)
            {
                var calls = random.Next(often / 2, often + 1);
                double ms = usual * (0.8 + random.NextDouble() / 2);
                await AddAsync(name, "ok", calls, ms);
                if (name == "SaveRepair") await AddAsync(name, "Conflict", 1, 15);
                if (random.Next(150) > 0) continue;
                await AddAsync(name, "exception", 1, 3000);
                var at = hour.AddMinutes(random.Next(60));
                if (at < now)
                    await db.Database.ExecuteSqlAsync(
                        $"INSERT INTO OperationProblems (At, Operation, Outcome, Milliseconds, ErrorType, UserId) VALUES ({at}, {name}, 'exception', 3000, 'TimeoutException', {Ann})");
            }

            Task<int> AddAsync(string name, string outcome, int calls, double ms) => db.Database.ExecuteSqlAsync(
                $"INSERT INTO OperationTotals (Hour, Operation, Outcome, UpToMs, Calls, TotalMs, MaxMs) VALUES ({hour}, {name}, {outcome}, {(int)ms}, {calls}, {calls * ms}, {ms})");
        }
        await transaction.CommitAsync();
    }
}
