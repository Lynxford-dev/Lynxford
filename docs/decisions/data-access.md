# EF Core is used directly; Lynxford adds only what it lacks

## Decision

- **No repository and no unit of work**: `DbContext` is both. Reads filter and project in the query; writes load, change and save once.
- **A request maps itself into an entity**, in `internal` methods: `ToClient()`, `ApplyTo(client)`. Only assignments, no queries and no rules.
- **A DTO projects itself from one**: a static `Projection` used inside the query. Mapping after `ToListAsync` reads every column and keeps the
  objects in the tab's memory.
- **Repeated queries are `IQueryable` extensions beside the entity**, named by purpose: `ForEdit()`, `VisibleTo(caller)`. `Include` is written only
  there. A list filter owns its query (`Apply`), shared by the list and its export.
- **An entity has a key Lynxford knows** (`IEntity<TId>`) and two small bases: `Entity<TId>` with [events](domain-events.md) and
  `AuditableEntity<TId, TUserId>` with who and when. Everything works on the interfaces; the bases save lines. `FindOrNotFoundAsync(id)` works after any query.
- **A row version is an interface the entity opts into** (`IVersioned`). `ExpectVersion(entity, version)` says which version the form showed: an
  update loads the row fresh, so a token alone catches nothing. It always sends an `UPDATE`, so one version covers the entity with its collections.
- **No change log.** History is SQL Server's temporal tables: nothing passes them by, and `UpdatedBy` is in the row. Our own log missed
  `ExecuteUpdate` and raw SQL.

## Rejected

- **A generic repository.** *Wins when* the storage behind it really changes. **One per aggregate**: *wins when* its load has a trap that every
  use case would have to remember; then a small internal class.
- **Specifications.** Query objects for a repository we do not have.
- **A mapper** (Mapster, AutoMapper). *Wins when* many plain DTOs match their entities field by field.
- **`Entity.Create(dto)`.** The entity would know the shape of a form. *Wins when* a factory guards invariants, and then it takes values.
- **One DTO for create and update.** "Used here, ignored there" reads worse.
- **An entity that names its map, specs or logs** (`Entity<TMap, TSpecs>`). *Wins when* generic operations for look-alike entities appear.
- **A framework that loads the entity a request names.** Hidden work; the shared context already saves the second query.
- **`AutoInclude()`.** Loads the collections on every query without a word.
- **A ladder of bases** (auditable + soft delete + tenant…). *Wins when* an app has one combination, and then the base is the app's own.
- **A row version on every entity.** *Wins when* nearly all of them are edited in forms. **A Guid set by the app**, as in ABP: `ExecuteUpdate` leaves it
  unchanged. *Wins when* the apps leave SQL Server. **Merging changed fields**: *wins when* conflicts start to hurt users.
- **A row in a log for each changed property.** *Wins when* the database is not SQL Server and history is needed.

## Worth knowing

- The name is `RowVersion`: `Version` is a common business word.
- A projection cannot use the context, only navigations.
- A filter takes "today" as a value from `TimeProvider`.

Sources: [efficient querying](https://learn.microsoft.com/ef/core/performance/efficient-querying),
[concurrency](https://learn.microsoft.com/ef/core/saving/concurrency),
[temporal tables](https://learn.microsoft.com/ef/core/providers/sql-server/temporal-tables),
[repositories are not mandatory](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design).
