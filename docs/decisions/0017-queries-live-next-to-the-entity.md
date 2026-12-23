# 0017. Repeated queries live next to the entity; a handler loads its data itself

Status: Accepted. Whose context a handler uses is changed by [0052](0052-an-operation-has-one-context.md).

## Context

Some query pieces repeat: what an edit form needs loaded (`Include`s), which rows a role may see, a list filter shared
by the grid and its export. Other templates answer with specifications (Ardalis.Specification), with a base entity that
names its map and specs (`Entity<TMap, TSpecs, TLogs>`), or with a framework that loads the entity a request names
into a request context before the validator and the handler run (an ASP.NET app before Lynxford did this).
CleanArchitectureWithBlazorServer loads in the handler (`FindAsync`, a "not found" check written each time) and has no
validator that queries.

## Decision

- **Named queries are `IQueryable` extensions in a `*Queries` class next to the entity**, named by their purpose, not
  "Full": `ForEdit` (the `Include`s an edit needs, `AsSplitQuery` with several collections), `VisibleTo(caller)`.
  `Include` is written only there. Reads need none: a projection reads related columns through navigations.
- **A list filter owns its query:** `internal IQueryable<Client> Apply(IQueryable<Client> clients, …)` on the filter
  record, used by the list and its export alike — the same rule as `ToClient()` and `Projection`
  ([0004](0004-dtos-own-their-mapping.md)). `WhereIf(condition, predicate)` keeps it one chain.
- **A handler loads what it changes, in its own context:**
  `await db.Clients.ForEdit().VisibleTo(caller).FirstOrNotFoundAsync(c => c.Id == id, "Client not found.", ct)`.
  Data rules ([0015](0015-validator-checks-the-request-then-the-data.md)) may read the same row again; a second read by
  primary key is accepted.

## Rejected

- **Specifications.** Query objects for a repository, which [0007](0007-no-repository.md) rejects.
- **A base entity naming its map, specs and logs** (`Entity<TMap, TSpecs, TLogs>`). It served generic code that found
  an entity's pieces by its type — a base repository or service. Without one, the link has no reader, and the entity
  would depend on its persistence ([0012](0012-entity-configuration-in-its-own-file.md)). *Wins when* generic operations
  for many look-alike entities appear (a paged list, delete, edit for reference data): then an entity carries a contract
  that generic code calls, such as `static abstract IQueryable<TSelf> ForEdit(IQueryable<TSelf>)`.
- **The framework loading the entity a request names** (`MainClientId` → `MainClient`, into the handler or a request
  context). In Blazor Server a handler lives as long as the circuit, so its constructor cannot carry one call's data;
  and an entity loaded in another context cannot be changed and saved by the handler's. Loading once per operation
  needs one context opened by the pipeline and shared by the data rules and the handler. *Wins when* moving real
  update operations to the pipeline shows many of them reading the same rows twice.
- **`AutoInclude()` in the configuration.** Loads the collections on every query, `Count()` included, without a word at
  the call.
- **An `IQueryFilter<T>` interface.** A marker until generic code calls it ([0005](0005-conventions-are-tests-not-interfaces.md));
  it comes with a generic paged list, together with `IProjection`.

## Consequences

- `Include` outside a `*Queries` class is caught by review only: reflection cannot see method bodies.
- A free-text search over an encrypted column is refused by the query guard ([0011](0011-encrypted-columns.md)); a filter
  searches lookup hashes. A filter takes "today" as a value from `TimeProvider`, never `DateTime.UtcNow`.

## Sources

- https://learn.microsoft.com/ef/core/querying/related-data/eager
- https://learn.microsoft.com/ef/core/querying/single-split-queries
- https://github.com/neozhu/CleanArchitectureWithBlazorServer (UpdateContactCommand: load in the handler)
