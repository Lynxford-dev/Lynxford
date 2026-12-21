# 0009. No change log in Lynxford; history comes from the database when needed

Status: Accepted

## Context

Lynxford 0.1 had `IChangeLogged`: an interceptor wrote one row per changed property. Ten fields edited at once became ten
unrelated rows, and the interceptor never saw `ExecuteUpdateAsync`, `ExecuteDeleteAsync` or raw SQL — so changes could
bypass the log. Nothing used it yet.

## Decision

The change log is removed. An app that needs the history of an entity uses **SQL Server temporal tables**
(`.IsTemporal()` in the entity's configuration): the database keeps every version of the row, nothing can bypass it,
EF reads it with `TemporalAll()` / `TemporalAsOf()`, and the `UpdatedBy` stamp in the row records who made each version.

## Rejected

- **Keep the per-property log.** See above. *Wins when* the database is not SQL Server and history is needed.
- **A hand-written `XxxLog` class per entity with a copy of every field.** The same as temporal tables, maintained by
  hand; the copy drifts from the entity.

## Consequences

- Temporal tables cannot be tested on SQLite; an app that uses them tests history on SQL Server.

## Sources

- https://learn.microsoft.com/ef/core/providers/sql-server/temporal-tables
