using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Lynxford.Timings;

// Once a minute, and once more when the app stops, moves the buffer into the database; once a day deletes what is old.
internal sealed partial class TimingsWriter(
    IServiceScopeFactory scopes, TimingsBuffer buffer, OperationTimingsOptions options, TimeProvider time, ILogger<TimingsWriter> logger)
    : BackgroundService
{
    private DateTime cleanedOn;

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        await using var db = await scope.ServiceProvider.GetRequiredService<OperationTimings>().OpenAsync(cancellationToken);
        if (db.Model.FindEntityType(typeof(OperationTotal)) is null)
            throw new InvalidOperationException(
                $"{db.GetType().Name} has no tables for timings: call ApplyLynxfordTimings() in OnModelCreating.");
        await base.StartAsync(cancellationToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        await SaveAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), time);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await SaveAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // The app is stopping: StopAsync writes the rest.
        }
    }

    // Never throws: numbers about the app may not bring the app down. What was not written waits for the next minute.
    [SuppressMessage("Design", "CA1031", Justification =
        "An exception escaping a background service stops the whole app; it is logged and the numbers wait.")]
    internal async Task SaveAsync(CancellationToken ct)
    {
        var (totals, problems) = buffer.Take();
        var saved = 0;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await using var db = await scope.ServiceProvider.GetRequiredService<OperationTimings>().OpenAsync(ct);
            foreach (var total in totals)
            {
                await AddAsync(db, total, ct);
                saved++;
            }

            db.AddRange(problems);
            await db.SaveChangesAsync(ct);
            problems = [];

            await DeleteOldAsync(db, ct);
        }
        catch (Exception e)
        {
            buffer.PutBack(totals.Skip(saved), problems);
            if (!ct.IsCancellationRequested) LogNotSaved(e);
        }
    }

    // The database does the addition, so two servers of one app can share a row.
    private static async Task AddAsync(DbContext db, OperationTotal total, CancellationToken ct)
    {
        if (await IncreaseAsync(db, total, ct)) return;
        try
        {
            db.Add(total);
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Another server has just added the same row; if it was anything else, the row is still not there.
            db.ChangeTracker.Clear();
            if (!await IncreaseAsync(db, total, ct)) throw;
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }

    private static async Task<bool> IncreaseAsync(DbContext db, OperationTotal total, CancellationToken ct) =>
        await db.Set<OperationTotal>()
            .Where(t => t.Hour == total.Hour && t.Operation == total.Operation && t.Outcome == total.Outcome && t.UpToMs == total.UpToMs)
            .ExecuteUpdateAsync(set => set
                .SetProperty(t => t.Calls, t => t.Calls + total.Calls)
                .SetProperty(t => t.TotalMs, t => t.TotalMs + total.TotalMs)
                .SetProperty(t => t.MaxMs, t => t.MaxMs > total.MaxMs ? t.MaxMs : total.MaxMs), ct) > 0;

    private async Task DeleteOldAsync(DbContext db, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        if (cleanedOn == now.Date) return;

        var oldTotals = now - options.KeepTotalsFor;
        await db.Set<OperationTotal>().Where(t => t.Hour < oldTotals).ExecuteDeleteAsync(ct);
        var oldProblems = now - options.KeepProblemsFor;
        await db.Set<OperationProblem>().Where(p => p.At < oldProblems).ExecuteDeleteAsync(ct);
        cleanedOn = now.Date;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Operation timings were not saved; the next try is in a minute")]
    private partial void LogNotSaved(Exception exception);
}
