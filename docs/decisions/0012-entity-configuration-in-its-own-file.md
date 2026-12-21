# 0012. Each entity is configured in its own file, never in `OnModelCreating`

Status: Accepted; the IL-reading check is superseded by [0013](0013-entity-configuration-checked-by-banned-api.md)

## Context

EF Core lets an app configure every entity inside `OnModelCreating`. In one app built before Lynxford that method grew to hundreds of
lines: keys, indexes, encrypted columns and owned types of every entity in one place, far from the entities, and every
change to any entity touched the same method. Code written by agents makes it worse — the easiest place to add one more
line is the end of that method.

## Decision

- Each entity's configuration is an `IEntityTypeConfiguration<T>` in its own file, next to the entity.
- `OnModelCreating` applies them and Lynxford's conventions, nothing else:
  `ApplyConfigurationsFromAssembly(...)`, then `ApplyLynxfordConventions()`.
- `LynxfordConventions.EntitiesAreConfiguredInTheirOwnFiles(assembly)` fails a test when a context calls
  `modelBuilder.Entity(...)` in its `OnModelCreating`. It reads the method's IL, so it needs no Roslyn and no EF
  reference; it sees only calls written in `OnModelCreating` itself.

## Rejected

- **`IEntity<TId, TMap>`, an entity naming its own mapping class.** The entity would depend on its persistence
  configuration, and Lynxford would need reflection to find what `ApplyConfigurationsFromAssembly` already finds.
- **A configuration class required for every entity.** Nothing for it to hold for a simple entity: EF's conventions
  already configure it. The rule is about where configuration goes, not that it must exist.
- **A Roslyn analyzer.** It would catch helper methods too, but costs a separate analyzer project for the same result
  in the common case. *Wins when* configuration starts hiding in helpers called from `OnModelCreating`.

## Consequences

- Model-wide settings (`HasDefaultSchema`, sequences, `ApplyLynxfordConventions`) still belong in `OnModelCreating`; only
  `Entity(...)` is refused.
- A helper method called from `OnModelCreating` can still configure entities unseen — review catches it.

## Sources

- https://learn.microsoft.com/ef/core/modeling/#grouping-configuration
