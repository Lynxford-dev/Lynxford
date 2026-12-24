using System.Collections.Concurrent;
using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lynxford.Data;

// Dispatches what entities raised: BeforeSave events inside the save, AfterSave events once the data is committed —
// right after the save, or when the open transaction commits. A rollback drops them; after a failed save they wait for the next try.
internal sealed partial class DomainEventDispatcher(IServiceProvider services) : ISaveChangesInterceptor, IDbTransactionInterceptor
{
    // A handler that raises its own event again would never let the save begin.
    private const int MostRounds = 100;

    // One interceptor serves every context of a scope, so what waits is kept per context.
    private readonly ConditionalWeakTable<DbContext, Waiting> waiting = [];

    private readonly ILogger logger = (ILogger?)services.GetService<ILogger<DomainEventDispatcher>>() ?? NullLogger.Instance;

    public async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not { } db) return result;
        GiveBack(db);
        // A BeforeSave handler may change entities that raise more events: repeat until none are left.
        for (var round = 1; Take(db, DispatchAt.BeforeSave) is { Count: > 0 } before; round++)
        {
            if (round > MostRounds)
                throw new InvalidOperationException($"BeforeSave handlers keep raising events: {before[0].Event.GetType().Name} is still there after {MostRounds} rounds.");
            foreach (var (_, domainEvent, _) in before)
                foreach (var (_, run) in Invoker.For(domainEvent).Handlers(services, domainEvent, db))
                    await run(cancellationToken);
        }
        // Taken now: after the save, deleted entities are no longer tracked.
        var after = Take(db, DispatchAt.AfterSave);
        // Its commit tells nobody, so the handlers would run for data that may yet be rolled back.
        if (after.Count > 0 && (Transaction.Current ?? db.Database.GetEnlistedTransaction()) is not null)
            throw new NotSupportedException("AfterSave events do not work inside a TransactionScope: use db.Database.BeginTransactionAsync.");
        waiting.GetOrCreateValue(db).Saving.AddRange(after);
        return result;
    }

    public InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result) =>
        eventData.Context?.ChangeTracker.Entries<IHasDomainEvents>().Any(e => e.Entity.DomainEvents.Count > 0) == true
            ? throw new NotSupportedException("Domain events are dispatched asynchronously: use SaveChangesAsync.")
            : result;

    public async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not { } db || !waiting.TryGetValue(db, out var wait)) return result;
        var saved = wait.Saving.Select(s => s.Event).ToList();
        wait.Saving.Clear();
        if (db.Database.CurrentTransaction is not null)
            wait.UntilCommit.AddRange(saved);
        else
            await DispatchAfterSaveAsync(saved, db);
        return result;
    }

    // What a failed save left behind. Not in SaveChangesFailedAsync: another interceptor may throw before it is called. An
    // entity still waiting to be saved gets its events back; one that was dropped or put right again takes them with it.
    private void GiveBack(DbContext db)
    {
        if (!waiting.TryGetValue(db, out var wait)) return;
        foreach (var (entity, domainEvent, wasUnchanged) in wait.Saving)
            if (db.Entry(entity).State is var state && state != EntityState.Detached && (state != EntityState.Unchanged || wasUnchanged))
                entity.DomainEvents.Add(domainEvent);
        wait.Saving.Clear();
    }

    public async Task TransactionCommittedAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not { } db || !waiting.TryGetValue(db, out var wait)) return;
        var committed = wait.UntilCommit.ToList();
        wait.UntilCommit.Clear();
        await DispatchAfterSaveAsync(committed, db);
    }

    // Before the commit: thrown after it, the caller would take saved data for lost.
    public InterceptionResult TransactionCommitting(DbTransaction transaction, TransactionEventData eventData, InterceptionResult result) =>
        eventData.Context is { } db && waiting.TryGetValue(db, out var wait) && wait.UntilCommit.Count > 0
            ? throw new InvalidOperationException("Domain events are dispatched asynchronously: commit with CommitAsync.")
            : result;

    public void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData) => Drop(eventData.Context);

    public Task TransactionRolledBackAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        Drop(eventData.Context);
        return Task.CompletedTask;
    }

    // A transaction disposed without a commit rolls back without telling anyone: a new one starts clean.
    public ValueTask<DbTransaction> TransactionStartedAsync(
        DbConnection connection, TransactionEndEventData eventData, DbTransaction result, CancellationToken cancellationToken = default)
    {
        Drop(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public DbTransaction TransactionStarted(DbConnection connection, TransactionEndEventData eventData, DbTransaction result)
    {
        Drop(eventData.Context);
        return result;
    }

    private static List<Raised> Take(DbContext db, DispatchAt at)
    {
        var taken = new List<Raised>();
        foreach (var entry in db.ChangeTracker.Entries<IHasDomainEvents>())
        {
            var events = entry.Entity.DomainEvents.Where(e => e.DispatchAt == at).ToList();
            foreach (var domainEvent in events)
                entry.Entity.DomainEvents.Remove(domainEvent);
            taken.AddRange(events.Select(e => new Raised(entry.Entity, e, entry.State == EntityState.Unchanged)));
        }
        return taken;
    }

    // The data is committed whatever happens here. The follow-up must not depend on the caller still waiting, so it
    // gets no cancellation; a handler that fails is logged and the others still run.
    private async Task DispatchAfterSaveAsync(List<IDomainEvent> events, DbContext db)
    {
        foreach (var domainEvent in events)
            foreach (var (handler, run) in HandlersAfterSave(domainEvent, db))
            {
                try
                {
                    await run(CancellationToken.None);
                }
#pragma warning disable CA1031 // the one place an AfterSave handler's failure is caught: the save stands, the error is logged
                catch (Exception ex)
#pragma warning restore CA1031
                {
                    LogHandlerFailed(logger, ex, handler, domainEvent.GetType().Name);
                }
            }
    }

    // A handler that cannot even be made is a failed one: the data is saved, and the caller must not think otherwise.
    private List<(string Handler, Func<CancellationToken, Task> Run)> HandlersAfterSave(IDomainEvent domainEvent, DbContext db)
    {
        try
        {
            return [.. Invoker.For(domainEvent).Handlers(services, domainEvent, db)];
        }
#pragma warning disable CA1031 // as above: the save stands, the error is logged
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogHandlerFailed(logger, ex, "(not created)", domainEvent.GetType().Name);
            return [];
        }
    }

    // ponytail: a rollback to a savepoint does not drop the events raised after it, EF does not say which savepoint it was.
    private void Drop(DbContext? db)
    {
        if (db is not null && waiting.TryGetValue(db, out var wait))
            wait.UntilCommit.Clear();
    }

    private sealed record Raised(IHasDomainEvents Entity, IDomainEvent Event, bool WasUnchanged);

    [LoggerMessage(Level = LogLevel.Error, Message = "Domain event handler {Handler} failed on {Event}; the save stands")]
    private static partial void LogHandlerFailed(ILogger logger, Exception exception, string handler, string @event);

    private sealed class Waiting
    {
        public List<Raised> Saving { get; } = [];

        public List<IDomainEvent> UntilCommit { get; } = [];
    }

    // Calls IDomainEventHandler<TEvent> for an event known only as IDomainEvent, without reflection per call.
    private abstract class Invoker
    {
        private static readonly ConcurrentDictionary<Type, Invoker> Cache = new();

        public static Invoker For(IDomainEvent domainEvent) =>
            Cache.GetOrAdd(domainEvent.GetType(), t => (Invoker)Activator.CreateInstance(typeof(Invoker<>).MakeGenericType(t))!);

        public abstract IEnumerable<(string Handler, Func<CancellationToken, Task> Run)> Handlers(
            IServiceProvider services, IDomainEvent domainEvent, DbContext db);
    }

    private sealed class Invoker<TEvent> : Invoker where TEvent : IDomainEvent
    {
        public override IEnumerable<(string Handler, Func<CancellationToken, Task> Run)> Handlers(
            IServiceProvider services, IDomainEvent domainEvent, DbContext db) =>
            services.GetServices<IDomainEventHandler<TEvent>>().Select(h =>
                (h.GetType().Name, (Func<CancellationToken, Task>)(ct => h.HandleAsync((TEvent)domainEvent, db, ct))));
    }
}
