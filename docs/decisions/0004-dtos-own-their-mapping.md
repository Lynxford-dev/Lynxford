# 0004. A request maps itself into an entity; a DTO projects itself from one

Status: Accepted

## Context

A write operation turns a request into an entity; a read operation turns entities into DTOs. Written inline, the write
mapping fills the middle of the service method (thirty assignments), and create and update repeat each other. On the
read side, mapping after `ToListAsync()` reads every column and keeps the objects in the browser tab's server memory.

## Decision

- **Write side:** the request holds its mapping as `internal` methods — `ToClient()` for create, `ApplyTo(client)` for
  update. Only assignments: no queries, no rules. A field that must not change on update is simply not mapped there.
  Parts shared by create and update are written once.
- **Read side:** a DTO holds a static `Expression<Func<TEntity, TDto>> Projection`, used inside the query:
  `db.Clients.Select(ClientCardDto.Projection)`. The projection is the mapping and runs as SQL.
- Everything about a DTO lives in its file. A new card field touches the request, the entity and the migration.

## Rejected

- **`Entity.Create(dto)` / `entity.Update(dto)`.** The entity would know the shape of a form and change with it. *Wins
  when* the entity is a real domain object whose factory checks invariants — then it takes values, not a DTO.
- **Mapping in the service.** Correct, but it is the noise that hides the use case.
- **A mapper (Mapster, AutoMapper) after materialisation.** Reads every column. Mapster's `ProjectToType` and
  Mapperly's queryable projections do run in SQL and are fine when fields match one to one. *Wins when* there are many
  plain DTOs whose fields all match the entity.
- **One upsert DTO for create and update.** When the two differ (fields set only once, a profile that is a snapshot on
  create and a dated change on edit), one type with "used here, ignored there" fields reads worse.

## Consequences

- `internal` keeps the entity out of the UI project, which sees the request's fields only.
- A projection in a DTO cannot use the `DbContext`; it needs navigation properties.

## Sources

- Blazor Server Engineering Guide, ch06 (the domain must not know requests), ch12 rule M-4.
- https://learn.microsoft.com/ef/core/performance/efficient-querying
