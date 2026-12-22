# 0014. Every user action goes through one pipeline

Status: Accepted. Supersedes [0002](0002-no-mediator.md). The scope an operation runs in is changed by
[0024](0024-every-operation-has-its-own-scope.md).

## Context

[0002](0002-no-mediator.md) kept the use case in a service method and named when a mediator would win: "twenty or more
operations share an identical prologue — measured, not felt". Measured in the app built before Lynxford: 154 public
methods returning a `Result`, in 29 services, each writing its own prologue (who calls, is the request valid, how long
did it take). The order is kept by discipline only, and code written by agents copies whichever method it saw last.
Lynxford is also becoming a template: the shape of an operation has to hold without a reviewer.

## Decision

**A source-generated mediator.** [Mediator](https://github.com/martinothamar/Mediator) (MIT): `Mediator.Abstractions`
in the application, `Mediator.SourceGenerator` only in the host. The generator wires handlers at compile time: a
message without a handler is a build error, not a runtime one. Lifetime `Scoped`, not the library's `Singleton`: in
Blazor Server the scope is the circuit, and the behaviours need its user.

**Two contracts, both naming their permission on the type.** A message without one does not compile:

```csharp
public interface IOperation<TResult> : ICommand<TResult>, IAuthorizedMessage;   // changes data
public interface IReadOperation<TResult> : IQuery<TResult>, IAuthorizedMessage; // only reads
```

`ICommand` / `IQuery` are the library's own; they let a behaviour run on writes only.

**One pipeline, outermost first:**

| Step | Runs on | Does |
|---|---|---|
| Telemetry | every message | an `Activity` per operation; a histogram `app.operation.duration` tagged with the operation and its outcome; a warning when slower than 500 ms (2 000 ms for the first 60 s or 50 calls, while JIT and caches warm up) |
| Authorization | `IAuthorizedMessage` | `TMessage.Permission` against the caller; refused before anything else learns about the request |
| Scope | the app's scope contract (e.g. `ICompanyScoped { Guid CompanyId }`) | the caller belongs to the scope the message names; who they are is kept for the rules and the handler of this call |
| Validation | `IOperation` | the request's own rules, then rules against the data ([0015](0015-validator-checks-the-request-then-the-data.md)) |
| Handler | | build, one save, a `Result` |

The scope step is the app's: Lynxford cannot know what a company or a tenant is. It is about twenty lines over the app's
own access check. The caller found there lives in an `AsyncLocal` for the length of the call, not in a scoped field:
a circuit's scope outlives one call, and two calls can overlap in it.

A behaviour stops the call by returning a failure, not by throwing. `Result` and `Result<T>` implement
`IOperationResult<TSelf>` with a `static abstract Fail(Failure)`, so a behaviour writes `TResponse.Fail(failure)` — no
reflection, no exceptions.

**One operation is one file.** The message, its validator, its data rules and its handler are nested types of the
message, top to bottom in the order the pipeline runs them. F12 on `Send(new CreateClientRequest(…))` lands in the file
that holds everything that runs. A feature with eight operations is eight files, not twenty-four. Handlers are
`internal sealed`: outside the application nothing can call one past the pipeline.

**Each feature registers its own services** in an installer next to it, and the host runs every installer with one
line — no central list that every feature edits:

```csharp
internal sealed class ClientsInstaller : IServiceInstaller
{
    public void Install(IServiceCollection services, IConfiguration configuration) =>
        services.AddScoped<IDomainEventHandler<ClientSaved>, ResyncObligations>();
}

builder.Services.InstallServices(builder.Configuration, typeof(AppDbContext).Assembly);
```

Handlers need no line there (the generator registers them), validators neither
(`AddOperationValidators(assembly)` registers every validator nested in a message; FluentValidation's own
`AddValidatorsFromAssembly` also takes the parts other validators build by hand, which the container cannot create).

**A read is the same shape without validation:** a message, a handler, `Select(Dto.Projection)`
([0004](0004-dtos-own-their-mapping.md)). After a write the page sends its query again; a command returns an id, not a
DTO, so what the screen shows has one source: the projection.

## Rejected

- **A service method per use case** ([0002](0002-no-mediator.md)). Fine at a handful of operations; at 154 the
  prologue is the part that drifts. *Wins when* an app has a few dozen operations at most and one author.
- **MediatR.** Commercial since 2025, and it resolves handlers by reflection at run time.
- **Exceptions turned into results in the pipeline** (a fallback handler that answers every exception with a message).
  It hides bugs; [0008](0008-only-two-save-failures-are-expected.md) keeps only two save failures expected.
- **Request / validator / handler in separate files.** Three to four files per operation for the same lines.
  *Wins when* operations grow past a couple of hundred lines; split that one, not all of them.
- **An `IApplicationDbContext` in front of the context.** Its `DbSet<T>` properties tie the application to EF Core
  anyway, and every table is declared twice. *Wins when* another team owns persistence or the store must be swappable.
  The provider (`UseSqlServer`, migrations) belongs in the host's infrastructure project, not in the application.
- **A mapper** for requests and DTOs — see [0004](0004-dtos-own-their-mapping.md).
- **One registration list per layer** (`AddApplication`, `AddInfrastructure`, as in CleanArchitectureWithBlazorServer).
  Every feature edits the same file. *Wins when* there are few features.
- **Registration by naming convention** (Scrutor). The lifetime is decided far from the service, and a rename changes
  the registration. *Wins when* hundreds of services follow one pattern with one lifetime.
- **Specifications** (Ardalis.Specification). They are query objects for a repository, which
  [0007](0007-no-repository.md) rejects; a filter used twice is an extension on `IQueryable`
  (`db.Clients.VisibleTo(caller)`).

## Consequences

- Imports and background jobs send operations too, so they pass the same checks. They need a caller: a system identity
  for jobs is not designed yet.
- Feature permissions are checked against a role → permission map the app provides; until it has one, the checker lets
  any signed-in user through and the scope step is the real gate.
- The checks move from review to the compiler and to conventions: `LynxfordConventions.EveryMessageIsAnOperation`,
  `HandlersAreInternal`. That the UI reaches the application only through `ISender` is still reviewed.
- `IOperation`, `IReadOperation` and the scope contract are not the marker interfaces [0005](0005-conventions-are-tests-not-interfaces.md)
  rejects: the mediator dispatches on them and they carry the permission or the scope. `IProjection` stays rejected.
- Package **Lynxford.Operations** (Mediator.Abstractions, Lynxford.Core): the contracts, the behaviours, `DataRules<T>` and
  `IServiceInstaller`. Domain events need EF Core and live in Lynxford.Data
  ([0016](0016-domain-events-dispatched-on-save.md)).

## Sources

- https://github.com/martinothamar/Mediator
- https://github.com/neozhu/CleanArchitectureWithBlazorServer (the same library and lifetime, behaviours compared)
- https://learn.microsoft.com/dotnet/core/diagnostics/distributed-tracing-instrumentation-walkthroughs
- https://learn.microsoft.com/dotnet/core/diagnostics/metrics-instrumentation
