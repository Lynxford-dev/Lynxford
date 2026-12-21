using System.Collections.Concurrent;
using System.Data.Common;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lynxford.Data;

// Dispatches what entities raised: BeforeSave events inside the save, AfterSave events once the data is committed —
// right after the save, or when the open transaction commits. A failed save or a rollback drops them.
internal sealed partial class DomainEventDispatcher(IServiceProvider services) : ISaveChangesInterceptor, IDbTransactionInterceptor
{
    // One interceptor serves every context of a scope, so what waits is kept per context.
    private readonly ConditionalWeakTable<DbContext, Waiting> waiting = [];

    private readonly ILogger logger = (ILogger?)services.GetService<ILogger<DomainEventDispatcher>>() ?? NullLogger.Instance;

    public async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not { } db) return result;
        // A BeforeSave handler may change entities that raise more events: repeat until none are left.
        while (Take(db, DispatchAt.BeforeSave) is { Count: > 0 } before)
            foreach (var domainEvent in before)
                foreach (var (_, run) in Invoker.For(domainEvent).Handlers(services, domainEvent, db))
                    await run(cancellationToken);
        // Taken now: after the save, deleted entities are no longer tracked.
        waiting.GetOrCreateValue(db).Saving.AddRange(Take(db, DispatchAt.AfterSave));
        return result;
    }

    public async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not { } db || !waiting.TryGetValue(db, out var wait)) return result;
        var saved = wait.Saving.ToList();
        wait.Saving.Clear();
        if (db.Database.CurrentTransaction is not null)
            wait.UntilCommit.AddRange(saved);
        else
            await DispatchAfterSaveAsync(saved, db);
        return result;
    }

    public Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        Drop(eventData.Context, w => w.Saving);
        return Task.CompletedTask;
    }

    public Task SaveChangesCanceledAsync(DbContextEventData eventData, CancellationToken cancellationToken = default)
    {
        Drop(eventData.Context, w => w.Saving);
        return Task.CompletedTask;
    }

    public async Task TransactionCommittedAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not { } db || !waiting.TryGetValue(db, out var wait)) return;
        var committed = wait.UntilCommit.ToList();
        wait.UntilCommit.Clear();
        await DispatchAfterSaveAsync(committed, db);
    }

    public void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData)
    {
        if (eventData.Context is { } db && waiting.TryGetValue(db, out var wait) && wait.UntilCommit.Count > 0)
            throw new InvalidOperationException("Domain events are dispatched asynchronously: commit with CommitAsync.");
    }

    public Task TransactionRolledBackAsync(
        DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        Drop(eventData.Context, w => w.UntilCommit);
        return Task.CompletedTask;
    }

    // A transaction disposed without a commit rolls back without telling anyone: a new one starts clean.
    public ValueTask<DbTransaction> TransactionStartedAsync(
        DbConnection connection, TransactionEndEventData eventData, DbTransaction result, CancellationToken cancellationToken = default)
    {
        Drop(eventData.Context, w => w.UntilCommit);
        return ValueTask.FromResult(result);
    }

    private static List<IDomainEvent> Take(DbContext db, DispatchAt at)
    {
        var taken = new List<IDomainEvent>();
        foreach (var entry in db.ChangeTracker.Entries<IHasDomainEvents>())
        {
            var events = entry.Entity.DomainEvents.Where(e => e.DispatchAt == at).ToList();
            foreach (var domainEvent in events)
                entry.Entity.DomainEvents.Remove(domainEvent);
            taken.AddRange(events);
        }
        return taken;
    }

    // The data is committed whatever happens here. The follow-up must not depend on the caller still waiting, so it
    // gets no cancellation; a handler that fails is logged and the others still run.
    private async Task DispatchAfterSaveAsync(List<IDomainEvent> events, DbContext db)
    {
        foreach (var domainEvent in events)
            foreach (var (handler, run) in Invoker.For(domainEvent).Handlers(services, domainEvent, db))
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

    private void Drop(DbContext? db, Func<Waiting, List<IDomainEvent>> list)
    {
        if (db is not null && waiting.TryGetValue(db, out var wait))
            list(wait).Clear();
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Domain event handler {Handler} failed on {Event}; the save stands")]
    private static partial void LogHandlerFailed(ILogger logger, Exception exception, string handler, string @event);

    private sealed class Waiting
    {
        public List<IDomainEvent> Saving { get; } = [];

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
