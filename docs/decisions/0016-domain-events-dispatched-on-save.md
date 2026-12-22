# 0016. An entity raises domain events; the save dispatches them

Status: Accepted

## Context

Some work follows a change: a saved client's obligations are recomputed, a notification goes out. Written in the
handler, it is forgotten by every other path that saves the same entity — an import, a job. Published from the handler
by hand (`events.PublishAsync(...)` after the save), the handler still has to remember it.

## Decision

- **The entity says what happened**, where it decides: `client.DomainEvents.Add(new ClientSaved(client.CompanyId, client.Id))`.
  The author chooses the moment; nothing is inferred from the change tracker. An entity that raises events is
  `IHasDomainEvents`, an interface like `IAuditable` and `ISoftDelete`, so it combines with them and with a base class
  the entity already has (`IdentityUser`). `ApplyLynxfordConventions` keeps the collection out of the model.
- **The save dispatches**, from an interceptor `UseLynxford` adds (Lynxford.Data: it needs EF Core); `UseDomainEvents`
  adds it alone, for an app with its own soft delete and audit stamps. Nobody calls a publisher.
  A handler is an `IDomainEventHandler<TEvent>` from DI and gets the context that saved:
  `Task HandleAsync(TEvent domainEvent, DbContext db, CancellationToken ct)`.
- **The event says when**, with one property and a default:

```csharp
public enum DispatchAt { AfterSave, BeforeSave }

public interface IDomainEvent
{
    DispatchAt DispatchAt => DispatchAt.AfterSave;
}
```

| | `AfterSave` (default) | `BeforeSave` |
|---|---|---|
| Runs | once committed: right after `SaveChanges`, or when the open transaction commits; dropped by a failed save or a rollback | inside the same `SaveChanges`, before the audit stamps |
| Sees | committed data | the pending changes |
| Its own changes | its own context or service | added to the given context, saved with the rest |
| If it fails | logged; the save stands; the handler hands its work to a background job | the whole save fails |
| For | anything outside: sync, notifications, messages | a row or counter that must commit together |

Every `AfterSave` handler of an event runs; one failing does not stop the others.

## Rejected

- **Publishing by hand after the save.** One more line to forget, on every path that saves.
- **A base entity class carrying the events** (as in CleanArchitectureWithBlazorServer). It gives `AddDomainEvent(...)`
  but takes the entity's only base class. *Wins when* every entity already derives from one base of the app's own.
- **Raising events from the change tracker** (any added or modified `Client` → `ClientSaved`). Nothing to write, but
  nothing to read either: the event happens without a line that says so.
- **One fixed rule for the moment** (deletions before the save, everything else after, as in
  CleanArchitectureWithBlazorServer). The author knows whether the work must commit together; a rule cannot.
- **Fire-and-forget publishing on a background channel.** In Blazor Server the handler can outlive its scope and its
  context, and its failure reaches no one.
- **An outbox now.** It guarantees delivery after a crash between commit and dispatch. *Wins when* a lost event cannot
  be healed otherwise; the app before Lynxford heals it by recomputing on start and daily. Added as a third `DispatchAt`
  value when needed.

## Consequences

- An entity that raises events carries the collection; the save empties it.
- Inside `ExecuteInTransactionAsync` (or any `BeginTransaction`) `AfterSave` events wait for the commit: a rollback
  must not leave a notification sent for data that does not exist. A transaction committed with the synchronous
  `Commit` while events wait throws.
- An `AfterSave` handler gets no cancellation: the data is committed, and the follow-up must not depend on the caller
  still waiting.
- Convention: `LynxfordConventions.EveryDomainEventHasAHandler`. Tests of the mechanism: `AfterSave` runs only after a
  successful save, a failing `AfterSave` handler neither fails the save nor stops the others, `BeforeSave` changes
  commit with the rest, a failing `BeforeSave` handler fails the save, a transaction holds `AfterSave` events until
  its commit and drops them on rollback.

## Sources

- https://learn.microsoft.com/ef/core/logging-events-diagnostics/interceptors#savechanges-interception
- https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation
