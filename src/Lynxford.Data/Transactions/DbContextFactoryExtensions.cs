using Microsoft.EntityFrameworkCore;

namespace Lynxford.Data;

/// <summary>Transactions that commit only when the action succeeds.</summary>
public static class DbContextFactoryExtensions
{
    /// <summary>
    /// Runs <paramref name="action"/> in a transaction and commits only if it returns success; a failure or an
    /// exception rolls everything back. A retry (the provider's execution strategy) gets a fresh context, so a
    /// half-done attempt never leaks into the next one. A retry runs the whole action again, and a connection lost
    /// during the commit can retry an attempt that did commit: with retries on, the action must be safe to run twice.
    /// A lambda that returns a value or a <see cref="Failure"/> needs its return type written out, so C# can tell
    /// which result it means: <c>async Task&lt;Result&lt;Guid&gt;&gt; (db, ct) => …</c>.
    /// </summary>
    public static async Task<TResult> ExecuteInTransactionAsync<TContext, TResult>(
        this IDbContextFactory<TContext> factory, Func<TContext, CancellationToken, Task<TResult>> action, CancellationToken ct = default)
        where TContext : DbContext
        where TResult : Result
    {
        await using var probe = await factory.CreateDbContextAsync(ct);
        var strategy = probe.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async attemptCt =>
        {
            await using var db = await factory.CreateDbContextAsync(attemptCt);
            await using var transaction = await db.Database.BeginTransactionAsync(attemptCt);

            var result = await action(db, attemptCt);
            if (result.IsSuccess) await transaction.CommitAsync(attemptCt);
            return result;
        }, ct);
    }
}
