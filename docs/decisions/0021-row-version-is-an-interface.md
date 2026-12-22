# 0021. A row version is an interface the entity opts into, checked with `ExpectVersion`

Status: Accepted

## Context

`SaveAsync` already turns `DbUpdateConcurrencyException` into `Conflict` / `Lynxford.Concurrency`
([0008](0008-only-two-save-failures-are-expected.md)), but Lynxford had no token to clash on and no way to say "the form
edited version X". The app before Lynxford had four entities with a `byte[] Version` row version, each wired by hand,
and one of them skipped the check when the form sent no version.

An update loads the row fresh, so a token alone catches almost nothing: only a save that races the load by
milliseconds. The protection comes from the form sending back the version it was loaded with.

CleanArchitectureWithBlazorServer has no row versions at all (the last save wins). ABP puts an app-set
`ConcurrencyStamp` on every aggregate.

## Decision

```csharp
public interface IVersioned { byte[] RowVersion { get; set; } }      // Lynxford.Data
db.ExpectVersion(entity, request.RowVersion);                        // before changing the loaded entity
```

- `ApplyLynxfordConventions` makes `RowVersion` a SQL Server `rowversion` (`IsRowVersion`) on every `IVersioned`
  entity, on the type that first implements it.
- `ExpectVersion` sets the version as the property's original value, so EF puts it in the `UPDATE`'s `WHERE`; a row
  changed in between fails the save with `Lynxford.Concurrency`. A null version is a bug and throws: the request's
  validator requires it.
- `ExpectVersion` also marks one of the entity's columns as modified, so the save always sends its `UPDATE`. Without it a
  save that changes only rows of the entity's collections (a client's contacts) sends none: the version is never
  checked, and the row keeps its old version, so the next form does not see the change either. One version therefore
  covers the entity with everything edited through it.
- No base class and no default: an entity opts in where a form edits it, like `ISoftDelete`. An app that wants it
  everywhere adds it to its own base ([0018](0018-entities-have-a-key-and-a-base.md)).
- The name is `RowVersion`, not `Version` as in Microsoft's example: `Version` is a common business property
  (a release number) and would clash.

## Rejected

- **A row version on `Entity` / `AuditableEntity` by default.** A column on every table that protects nothing until a
  form sends the version back. *Wins when* nearly every entity is edited in a form and the opt-in is forgotten.
- **An app-set token (a new Guid on each save), as ABP does.** Works on every database, but an `ExecuteUpdate` or raw
  SQL leaves it unchanged, so those edits are silently overwritten. *Wins when* Lynxford's apps leave SQL Server
  (PostgreSQL has `xmin` instead).
- **Checking which fields changed (merge instead of conflict).** More code for a rare case. *Wins when* conflicts on
  one record start to hurt users.

## Sources

- https://learn.microsoft.com/ef/core/saving/concurrency
- https://learn.microsoft.com/sql/t-sql/data-types/rowversion-transact-sql
