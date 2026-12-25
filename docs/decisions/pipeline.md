# Every user action goes through one pipeline, in a scope of its own

In the app before Lynxford 154 methods in 29 services each wrote the same beginning by hand: who calls, is the request valid, how long
did it take. Only discipline kept the order.

## Decision

- **A source-generated mediator** ([Mediator](https://github.com/martinothamar/Mediator), MIT). A message without a handler is a build error. The
  generator is only in the host.
- **A message names its permission on its type** or does not compile: `IOperation<TResult>` changes data, `IReadOperation<TResult>` reads.
- **The steps, outermost first:** telemetry → authorization → the app's own scope step (does the caller belong to this company?) →
  [validation](validation.md) → handler. Permission comes first, so a stranger learns nothing about the request. The scope step is the app's:
  Lynxford cannot know what a company is.
- **A step stops the call by returning a failure**, not by throwing: `TResponse.Fail(failure)`, no reflection.
- **One operation is one file**: message, validator, data rules and handler nested in the order they run. F12 on `Send` lands there. Handlers
  are `internal sealed`, so nobody calls one past the pipeline.
- **Every message sent from outside runs in its own DI scope** (`AddOperationScopes`). In Blazor Server the scope would be the browser tab's: rows
  loaded an hour ago, two clicks on one `DbContext`. A message sent from a handler joins the scope it is in.
- **What belongs to the caller is asked for by name**: `OperationScope.FromCaller<T>()`. The new scope has no signed-in user.
- **An operation has one `DbContext`**, shared by the scope step, the data rules and the handler; they take it in the constructor. What
  the scope step loaded is not loaded again. `IDbContextFactory` is for background services, `ExecuteInTransactionAsync` and parallel queries.
- **A missing step is an error, not a warning.** Operations with permissions and no `AuthorizationBehavior` stop the start: everyone could do
  everything. A package with operations of its own stops the start as well when `AddMediator` does not name it. `IMediator` outside an operation throws, and Lynxford.Blazor refuses to send without `AddOperationScopes`.
- **The app's `IPermissionChecker` says no to a permission it does not know**, or each new operation is open to everybody.
- **Each feature registers its own services** in an `IServiceInstaller` beside it; no central list that every feature edits.
- **A command answers with an id**, not a DTO: what the screen shows has one source, the query.

## Rejected

- **A service method per use case.** The first version. *Wins when* an app has a few dozen operations and one author.
- **MediatR.** Commercial since 2025, and finds handlers by reflection.
- **Request, validator and handler in separate files.** *Wins when* one operation grows past a couple of hundred lines.
- **`IApplicationDbContext`.** It ties the application to EF Core all the same and declares each table twice. *Wins when* another team owns the store.
- **One registration list per layer**, or registration by naming convention. *Wins when* there are few features, or hundreds of
  look-alike services.
- **The tab's scope with short-lived contexts from the factory.** Protects the context, not the other scoped services. *Wins when* nothing
  scoped keeps state between calls.
- **`OwningComponentBase`.** Lives as long as the page. *Wins when* one unit of work spans several clicks.
- **Copying the user into the new scope.** The library would have to know every service that carries it.
- **A context opened by a step of ours.** The pipeline would depend on EF, and DI already does the work.
- **Adding a forgotten step ourselves.** The order is the app's; a wrong place is as bad as none.

## Worth knowing

- A message sent from a handler shares the context: its save also saves what the outer handler has changed so far.
- One context runs one query at a time: no `Task.WhenAll` over it. `ExecuteInTransactionAsync` opens a new context for each attempt.
- A recorder of [timings](timings.md) that fails is logged: the work is done, and an exception would have the user do it twice.
- An app that serves only HTTP requests has the right scope without `AddOperationScopes`.
- Jobs and imports that send operations need a caller; a system identity for them is not designed yet.

Sources: [Blazor and EF Core](https://learn.microsoft.com/aspnet/core/blazor/blazor-ef-core),
[service lifetimes in Blazor](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/dependency-injection#service-lifetime).
