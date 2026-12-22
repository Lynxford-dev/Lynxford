# 0024. Every operation runs in its own DI scope

Status: Accepted. Changes in [0014](0014-operations-go-through-one-pipeline.md) what "the scope" of an operation is.

## Context

[0014](0014-operations-go-through-one-pipeline.md) runs the pipeline in the caller's scope. In Blazor Server that is the
circuit, which lives as long as the browser tab. Everything registered as scoped is then shared by every click: a
`DbContext` keeps rows loaded an hour ago, and two clicks that overlap use it at once, which EF Core refuses. An HTTP
request does not have the problem, because its scope ends with it. Moving an existing app onto Lynxford showed it: its scoped
services were written for a request.

## Decision

```csharp
builder.Services.AddMediator(…);
builder.Services.AddOperationScopes();   // after AddMediator: it replaces the ISender registered there
```

- **`ISender` opens a scope per message** (`ScopedSender`). The handler, the data rules and the pipeline steps share its
  scoped services, and it ends with the call. A stream keeps its scope until it ends.
- **A message sent from inside an operation joins its scope**: one unit of work, not a second one beside it.
- **What belongs to the caller is asked for by name.** The new scope has no signed-in user: the circuit's
  `AuthenticationStateProvider` lives in the circuit's scope. `OperationScope.FromCaller<T>()` gives the caller's service;
  outside an operation it gives the scope's own, so one `ICurrentUserId` works in both places.
- **`IMediator` is refused outside an operation** by `OperationScopeGuard`, the first step of the pipeline: it would run
  in the circuit's scope without a word. Streams are not checked, because the mediator runs them through other behaviours;
  no `IOperation` is a stream.
- It is a line the app adds, not a default: an app that serves only HTTP requests has the right scope already.

## Rejected

- **The circuit's scope and only short-lived contexts from `IDbContextFactory`** (0014 as written). It protects the
  context, not the other scoped services. *Wins when* nothing scoped keeps state between calls.
- **`OwningComponentBase`.** A scope per component, so it lives as long as the page, and every page has to remember it.
  *Wins when* a component really needs one unit of work across several clicks.
- **Copying the caller's user into the new scope.** The library would have to know every service that carries the user.
  *Wins when* there is one such service and its type is fixed.

## Consequences

- `ICurrentUserId`, `IPermissionChecker` and the app's scope step read the user through `FromCaller`. One that takes
  `AuthenticationStateProvider` in its constructor gets the operation's own, which knows no user.
- What the scope step finds may be kept in a scoped service; the `AsyncLocal` of 0014 is needed only without operation
  scopes.
- Handlers still take `IDbContextFactory`. One context shared by the steps of an operation is now possible, but not
  decided: see the [backlog](../backlog.md).

## Sources

- https://learn.microsoft.com/aspnet/core/blazor/fundamentals/dependency-injection#service-lifetime
- https://learn.microsoft.com/aspnet/core/blazor/blazor-ef-core
- https://learn.microsoft.com/dotnet/core/extensions/dependency-injection#scope-validation
