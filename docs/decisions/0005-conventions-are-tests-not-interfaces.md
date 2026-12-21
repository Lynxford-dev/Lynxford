# 0005. Conventions are checked by tests, not marker interfaces

Status: Accepted

## Context

We want guarantees, for people and for AI agents: every request has a validator, services never hand entities to the
UI, components never hold a `DbContext`. An obvious tool is an interface — `ICommand<TSelf>` with a static abstract
validator, `IProjection<TSource, TSelf>` — so a missing piece does not compile.

## Decision

The guarantees are architecture tests, one line each, from the Lynxford.Conventions package:

```csharp
[Fact] public void Every_request_has_a_validator() => LynxfordConventions.EveryRequestHasAValidator(App, "OldRequest");
[Fact] public void Services_never_return_entities() => LynxfordConventions.ServicesNeverReturnEntities(App, typeof(AppDbContext));
[Fact] public void Components_never_hold_a_db_context() => LynxfordConventions.ComponentsDoNotInjectDbContext(Web);
```

Old code is listed by name as a known gap; the list only shrinks. An agent runs the tests as it runs the build.

## Rejected

- **Marker interfaces.** `ICommand` with a static validator made every request depend on FluentValidation and was not a
  standard pattern; Microsoft's design guidelines advise against marker interfaces. `IProjection` only proves a DTO has
  a projection, not that anyone uses it — the real risk (mapping after `ToListAsync`, returning entities) stays open.
  *Wins when* a guarantee must hold in code that has no tests.
- **Our own Roslyn analyzers.** The heaviest code to write and keep for what a reflection test does. *Wins when* the
  rule is about code inside method bodies, which reflection cannot see.

## Consequences

- Checked against a real app built before Lynxford: it found exactly the two requests written before the convention, and nothing else.
- A convention that cannot be checked (a projection used inside the query) is written in the guide and reviewed.

## Sources

- https://learn.microsoft.com/dotnet/standard/design-guidelines/interface (avoid marker interfaces)
- Blazor Server Engineering Guide, ch44 ("anything you want to enforce repeatedly belongs in an analyser or an
  architecture test, not in a comment").
