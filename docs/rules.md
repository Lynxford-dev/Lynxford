# The Lynxford rules

Every rule says where it comes from and what checks it. **Microsoft** = an official Microsoft rule or document.
**Lynxford** = our own decision, with its decision record. Enforcement: **build** (Lynxford.Rules fails the build),
**test** (a Lynxford.Conventions convention), **type** (the compiler), **review** (nothing automatic).

Relax a rule only with a written reason: `.editorconfig` for a project, `#pragma warning disable X // why` for a line.

## Logging

| Rule | Source | Checked by |
|---|---|---|
| A log message is a constant template with named values, never `$"…"` | Microsoft, CA2254 | build |
| Values match the placeholders | Microsoft, CA2017 | build |
| Placeholders are `{PascalCase}` | Microsoft, CA1727 | build |
| All logging goes through `[LoggerMessage]` methods (no boxing, no work when the level is off) — strict on purpose; relaxed only if it proves wrong | Microsoft, CA1848 | build |
| Timings are kept as totals in the app's database, logs go outside it; EF's SQL text is off | Lynxford, [timings](decisions/timings.md) | review |

## Async

| Rule | Source | Checked by |
|---|---|---|
| No `.Result`, `.Wait()`, `GetResult()` | Microsoft, CA1849 · VS Threading VSTHRD002 | build |
| No `async void` | VSTHRD100 | build |
| An async call's task is awaited or kept | VSTHRD110 | build |
| A `CancellationToken` is passed on | Microsoft, CA2016 | build |
| EF saves are async (`SaveChanges` is banned) | Microsoft, EF Core async docs | build (banned API) |

## Exceptions and failures

| Rule | Source | Checked by |
|---|---|---|
| Expected failures are a `Result`, not exceptions | Microsoft, exception best practices; the `Result` type is Lynxford's choice, [failures](decisions/failures.md) | type |
| Never catch `Exception` wholesale — except the one handler per kind of error (the action button), which says why in its `#pragma` | Microsoft, CA1031 | build |
| Never throw `Exception` / `SystemException` | Microsoft, CA2201 | build |
| Only concurrency and a taken unique value are expected save failures | Microsoft, EF concurrency docs; [failures](decisions/failures.md) | review (`SaveAsync`) |

## Suppressions

| Rule | Source | Checked by |
|---|---|---|
| A `#pragma warning disable` says why on the same line (`// reason`) | Lynxford: a rule switched off without a reason cannot be reviewed | test: `SuppressionsSayWhy` |

## Resources and APIs

| Rule | Source | Checked by |
|---|---|---|
| A disposable is disposed | Microsoft, CA2000 | build |
| Time comes from an injected `TimeProvider` (`DateTime.Now/UtcNow/Today` are banned) | Microsoft, TimeProvider docs | build (banned API) |
| `HttpClient` comes from `IHttpClientFactory` or a typed client (`new HttpClient()` is banned) | Microsoft, HttpClient guidelines | build (banned API) |
| No lazy loading (`UseLazyLoadingProxies` is banned) | Microsoft, EF efficient querying | build (banned API) |
| Types are internal unless a user must name them | Microsoft, CA1515 | build (off in Razor projects: the Razor compiler makes components public) |
| No static members on generic types | Microsoft, CA1000 (in the recommended set) | build |

## Data access in Blazor Server

| Rule | Source | Checked by |
|---|---|---|
| One short-lived context per operation, shared by its steps; `IDbContextFactory` outside operations | Microsoft, Blazor with EF Core; [pipeline](decisions/pipeline.md) | test: `ComponentsDoNotInjectDbContext` (components); review (services) |
| No repository or unit of work over EF Core | Microsoft, persistence layer design; [data-access](decisions/data-access.md) | review |
| Reads project in the query (`Select(Dto.Projection)`), never map after `ToListAsync` | Microsoft, EF efficient querying | review |
| Operations return DTOs, never entities | Lynxford, [data-access](decisions/data-access.md) | test: `ServicesNeverReturnEntities`, `OperationsNeverReturnEntities` |
| Each entity is configured in its own `IEntityTypeConfiguration<T>` file; `OnModelCreating` only applies them | Microsoft, EF Core "Grouping configuration"; [rules-and-tests](decisions/rules-and-tests.md) | build (banned API: `ModelBuilder.Entity<T>()`), [rules-and-tests](decisions/rules-and-tests.md) |
| Every entity is an `IEntity<TId>`: it derives from `Entity<TId>` / `AuditableEntity<TId, TUserId>`, or implements the interfaces when its base is taken | Lynxford, [data-access](decisions/data-access.md) | test: `EveryDbSetIsAnEntity` |
| Repeated queries are `IQueryable` extensions in a `*Queries` class next to the entity, named by purpose (`ForEdit`, `VisibleTo`); `Include` is written only there | Lynxford, [data-access](decisions/data-access.md) | review |
| A list filter owns its query (`Apply`), shared by the list and its export | Lynxford, [data-access](decisions/data-access.md) | review |
| A handler loads what it changes itself (`FindOrNotFoundAsync(id)`) | Lynxford, [data-access](decisions/data-access.md) | review |
| Read only what you need: bounded results, paging at the source | Microsoft, EF efficient querying | review |
| A cached answer (`ICached`) does not depend on who asks, and is dropped after the change is saved | Lynxford, [cache](decisions/cache.md) | review |
| The cache is the last step of the pipeline | Lynxford, [cache](decisions/cache.md) | startup |
| Settings are an `ISettings` class behind its own interface; what must be given is `required` | Microsoft, dependency inversion; [settings](decisions/settings.md) | startup |
| Personal data is stored encrypted (`.Encrypted()`) | Microsoft, data protection guidance; [encryption](decisions/encryption.md) | review |
| The context factory is scoped and not pooled, so audit stamps get the current user, not a shared one | Microsoft, DI service lifetimes; Lynxford | run time (`UseLynxford` throws on the root provider) |
| A query never filters or sorts by an encrypted column; a lookup hash is queried instead | Lynxford, [encryption](decisions/encryption.md) | run time (the query guard throws) |

## Forms

| Rule | Source | Checked by |
|---|---|---|
| A form's rules are its operation's validator, never a second set in the page | Lynxford, [forms](decisions/forms.md) | review |
| A form binds to the operation it sends; the page has a form class of its own only when the screen differs from the operation | Lynxford, [forms](decisions/forms.md) | review |
| A field that does not apply is cleared by the operation, not by the page | Lynxford, [forms](decisions/forms.md) | review |
| A submit button is never disabled for an empty field | Lynxford, [forms](decisions/forms.md) | type (`LynxSubmit` does not do it) |
| What a component's code depends on is a `[Parameter]`; it never looks into `Attributes` | Lynxford, [forms](decisions/forms.md) | review |
| `lynx.css` is linked before the app's stylesheet; a component is restyled by a variable or one class, never `!important` | Lynxford, [styles](decisions/styles.md) | review |
| Components work in Chrome 109: no Popover API, new CSS only with a fallback | Lynxford, [forms](decisions/forms.md) | review, in that browser |

## Shape of an operation

| Rule | Source | Checked by |
|---|---|---|
| Every user action is a message sent through the pipeline (`ISender.Send`); the UI calls nothing else in the application | Lynxford, [pipeline](decisions/pipeline.md) | review (components never take a context: `ComponentsDoNotInjectDbContext`) |
| Every operation runs in its own DI scope (`AddOperationScopes`); the signed-in user comes from `OperationScope.FromCaller` | Lynxford, [pipeline](decisions/pipeline.md) | run time (a message sent through `IMediator` throws); review |
| A message is an `IOperation` (writes) or an `IReadOperation` (reads) and names its permission on the type | Lynxford, [pipeline](decisions/pipeline.md) | type (no permission → no build); test: `EveryMessageIsAnOperation` |
| A message acting inside a scope (a company, a tenant) says so with the app's scope contract; the pipeline checks membership before validation | Lynxford, [pipeline](decisions/pipeline.md) | review |
| One operation is one file: the message with its validator, data rules and handler nested, in pipeline order | Lynxford, [pipeline](decisions/pipeline.md) | review |
| Handlers are `internal sealed` | Lynxford, [pipeline](decisions/pipeline.md) | test: `HandlersAreInternal` |
| One request type per write operation (no long parameter lists) | Fowler, "Introduce Parameter Object" | type (a message is one type) |
| Every operation that changes something and takes more than ids and flags has a validator that checks the request only, or data rules | Lynxford, [validation](decisions/validation.md) | test: `EveryRequestHasAValidator` |
| Rules against stored data are `DataRules<T>`; they run after the request's own rules and report every broken rule at once; the handler checks nothing | Lynxford, [validation](decisions/validation.md) | review |
| A form validates as the user types with the request's own validator | Lynxford, [validation](decisions/validation.md) | review |
| A request maps itself (`internal ToX()` / `ApplyTo(x)`); a DTO projects itself | Lynxford, [data-access](decisions/data-access.md) | review |
| After a write the page sends its query again; a command returns an id, not a DTO | Lynxford, [pipeline](decisions/pipeline.md) | review |
| Work that follows a change is a domain event the entity raises (`DomainEvents.Add`); nobody publishes by hand | Lynxford, [domain-events](decisions/domain-events.md) | review |
| Every domain event has a handler | Lynxford, [domain-events](decisions/domain-events.md) | test: `EveryDomainEventHasAHandler` |
| Each feature registers its services in its own `IServiceInstaller`; there is no central registration list | Lynxford, [pipeline](decisions/pipeline.md) | review |
| Business code takes no outside SDK directly (`Azure.*`, `HttpClient`, bots) | Microsoft, Clean Architecture dependency rule | test: `DoesNotDependOn` |
| An app in another language translates every text of the packages | Lynxford, [texts](decisions/texts.md) | test: `TextsAreTranslated` |

## Considered and dropped

| Rule | Why dropped |
|---|---|
| `ConfigureAwait(false)` everywhere in Lynxford (CA2007) | [rules-and-tests](decisions/rules-and-tests.md) |
| Marker interfaces (`IProjection`) | [rules-and-tests](decisions/rules-and-tests.md); `ICommand`/`IQuery` came back as the mediator's contracts, [pipeline](decisions/pipeline.md) |
| A mapping class required for every entity | Nothing it would check; EF's own `IEntityTypeConfiguration` is used where a mapping is needed |
| A change log interceptor | [data-access](decisions/data-access.md) |
| A mapper (Mapster, AutoMapper) | [data-access](decisions/data-access.md) |
| An `IApplicationDbContext` in front of the context | [pipeline](decisions/pipeline.md) |
| Specifications (Ardalis.Specification) | [data-access](decisions/data-access.md) |
| A base entity naming its map and specs (`Entity<TMap, TSpecs>`) | [rules-and-tests](decisions/rules-and-tests.md), [data-access](decisions/data-access.md) |
| The framework loading the entity a request names | [data-access](decisions/data-access.md) |
| `AutoInclude()` | [data-access](decisions/data-access.md) |
| A package around Hangfire (Lynxford.Jobs) | [email](decisions/email.md) |
| A ladder of base entities (auditable, auditable + soft delete, …) | [data-access](decisions/data-access.md) |
| A pipeline step that turns any exception into a message | [failures](decisions/failures.md), [pipeline](decisions/pipeline.md) |
