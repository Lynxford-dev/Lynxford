# 0052. An operation has one context, shared by its steps

Status: Accepted. Changes in [0017](0017-queries-live-next-to-the-entity.md) whose context a handler uses.

## Context

[0017](0017-queries-live-next-to-the-entity.md) let every handler open its own context and waited for real updates to show
double reads. They did: the access step loaded the client, dropped it, and the handler loaded it again. A shared context was not
possible then, because the scope was the circuit's. Since [0024](0024-every-operation-has-its-own-scope.md) an operation has
its own scope.

## Decision

**The access step, the data rules and the handler take `AppDbContext` in the constructor.** Nothing to register:
`AddDbContextFactory` also registers the context itself as scoped, so the operation's scope makes one and disposes it.
What the access step loaded with tracking is already in the handler's context: `FindOrNotFoundAsync` gives that same
object, and the app's scope step can hand it over directly.

`IDbContextFactory` stays for what lives longer than an operation or needs a second context: background services,
`ExecuteInTransactionAsync`, queries that run at the same time.

## Rejected

- **A context in Lynxford's own pipeline step.** It would have to know EF ([0010](0010-packages-split-by-dependency.md)), and
  DI already does the work.
- **A context per handler from the factory** (0017). *Wins when* the app does not call `AddOperationScopes`: there a scoped context
  lives as long as the browser tab.

## Consequences

- A retry on a lost connection is the save's own and needs nothing. `ExecuteInTransactionAsync` opens a fresh context for each
  attempt, so entities loaded outside must not be used inside it.
- A message sent from a handler shares the context: its save also saves what the outer handler has changed so far.
- One context runs one query at a time: no `Task.WhenAll` over it.
- A component still never takes a context (`ComponentsDoNotInjectDbContext`): its scope is the circuit's.

## Sources

- https://learn.microsoft.com/ef/core/dbcontext-configuration/#use-a-dbcontext-factory
- https://learn.microsoft.com/aspnet/core/blazor/blazor-ef-core
