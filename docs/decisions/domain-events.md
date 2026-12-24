# An entity raises domain events; the save dispatches them

Work that follows a change (recompute, notify) is forgotten by the next path that saves the same entity when a handler does it by hand.

## Decision

- **The entity says what happened**, where it decides: `client.DomainEvents.Add(new ClientSaved(…))`. Nothing is guessed from the change tracker.
- **The save dispatches**, from an interceptor of `UseLynxford` (`UseDomainEvents` adds only this part). A handler is an `IDomainEventHandler<TEvent>`
  from DI and gets the context that saved. It handles exactly its event, not the ones derived from it.
- **The event says when**, with a default:

| | `AfterSave` (default) | `BeforeSave` |
|---|---|---|
| Runs | once committed: after `SaveChangesAsync`, or when the open transaction commits | inside the same save, before the audit stamps |
| Its own changes | in its own context or service | in the given context, saved with the rest |
| If it fails | logged, the others run, the save stands | the whole save fails |
| For | anything outside: sync, letters | a row that must commit together |

- **After a failed save the events wait for the next try** on the same context; the user corrects the code and saves again. A rollback drops them.
- **What cannot dispatch throws before anything is saved**: `SaveChanges` without `Async`, a synchronous `Commit` while events wait, `AfterSave` events in
  a `TransactionScope`.

## Rejected

- **Publishing by hand after the save.** One more line to forget on each path.
- **A base class that carries the events.** Takes the entity's only base. Ours is optional.
- **Events from the change tracker.** They happen without a line that says so.
- **One fixed moment for all.** The author knows what must commit together.
- **A background channel.** The handler outlives its scope, and its failure reaches nobody.
- **An outbox now.** *Wins when* a lost event cannot be healed by recomputing; then it is a third `DispatchAt`.

## Worth knowing

- An `AfterSave` handler gets no cancellation: the data is saved, whoever waits.
- `BeforeSave` handlers that raise events without end are stopped after 100 rounds.
- A rollback to a savepoint does not drop the events raised after it: EF does not say which savepoint it was.

Source: [EF interceptors](https://learn.microsoft.com/ef/core/logging-events-diagnostics/interceptors#savechanges-interception).
