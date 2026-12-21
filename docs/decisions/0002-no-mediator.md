# 0002. No mediator: a service method is the use case

Status: Superseded by [0014](0014-operations-go-through-one-pipeline.md)

## Context

Teams often route every request through a mediator (MediatR or a hand-made one): `Send(command)` finds a handler, and
pipeline steps (pre-processors, validation behaviours) run around it. It gives a uniform shape. The apps Lynxford is for are
Blazor Server apps: the UI and the services live in one process, often in one assembly.

## Decision

A component calls a service method directly. One public method is one use case and owns, in this order:
access → request validation → database checks → work → one save → a `Result`. The uniform shape comes from that fixed
order, the request types and the conventions ([0003](0003-validator-checks-the-request-only.md),
[0005](0005-conventions-are-tests-not-interfaces.md)), not from indirection.

A concern that is truly the same around every method (logging, timing) goes into a decorator over the service
interface, registered in one place.

## Rejected

- **A mediator.** In one process there is no boundary for it to span. "Go to definition" on `Send(...)` lands on
  `IRequest`, not on the code that runs; a removed handler is a runtime error instead of a compile error; every
  operation becomes a request, a handler and a registration. MediatR is also commercial since 2025.
  *Wins when* twenty or more operations share an identical prologue — measured, not felt — or when requests cross a
  process boundary (a queue, a separate API).
- **Authorization in a pipeline step or middleware.** In Blazor Server a click is a call inside an open circuit, not an
  HTTP request, and the same method is reached from imports, jobs and tests. The check lives in the method that does
  the work.

## Consequences

- Existing code that works with a mediator is not rewritten to remove it.

## Sources

- Blazor Server Engineering Guide, ch10 (authorization in the method), ch15 (the mediator question).
- https://learn.microsoft.com/aspnet/core/blazor/security/
