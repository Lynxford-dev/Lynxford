# 0007. No repository or unit of work over EF Core

Status: Accepted. Inside an operation the context is one, shared by its steps, since [0052](0052-an-operation-has-one-context.md).

## Context

Many .NET codebases wrap EF Core in `IRepository<T>` and `IUnitOfWork`, often registered as scoped. In Blazor Server a
scoped service lives as long as the browser tab, so a scoped `DbContext` inside it is shared by every component of the
tab: Microsoft warns that this "can be problematic", and parallel queries fail.

## Decision

- Services use `IDbContextFactory<T>` and one short-lived context per operation (`await using`).
- No repository, no unit of work: `DbContext` is already both. Reads filter and project in the query; writes load,
  change and save once.
- Lynxford.Data adds only what EF lacks: soft delete, audit stamps, collection sync, `SaveAsync` and a transaction that
  commits on success.

## Rejected

- **A generic repository.** Lossy over `DbSet<T>`, and the `IQueryable` escape hatch added later proves it. *Wins
  when* the storage behind it really changes (several databases or an outside API behind one interface).
- **A per-aggregate repository by default.** *Wins when* one aggregate has a non-obvious load shape that fails silently
  if a use case forgets it; then a small internal class, not an interface.

## Sources

- https://learn.microsoft.com/aspnet/core/blazor/blazor-ef-core
- https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-design
  ("EF DbContext implements both the Repository and the Unit of Work patterns"; "Repositories shouldn't be mandatory")
