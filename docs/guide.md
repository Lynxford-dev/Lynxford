# Writing an app on Lynxford

How one operation is written, and why. The reasons are in [the decision records](decisions/README.md); the full list of
rules with their sources is in [rules](rules.md).

## Set up

An app needs .NET 10. The packages are on nuget.org; take the same version of all of them.

```xml
<PackageReference Include="Lynxford.Core" />
<PackageReference Include="Lynxford.Data" />
<PackageReference Include="Lynxford.Operations" />
<PackageReference Include="Mediator.SourceGenerator" />   <!-- the host only: wires handlers at compile time -->
<PackageReference Include="FluentValidation.DependencyInjectionExtensions" />
<PackageReference Include="Lynxford.Rules" />              <!-- every project: the rules fail the build -->
<PackageReference Include="Lynxford.Conventions" />                <!-- the test project -->
<PackageReference Include="EntityFrameworkCore.Exceptions.SqlServer" />
```

```csharp
services.AddDbContextFactory<AppDbContext>((sp, o) => o
    .UseSqlServer(connectionString)
    .UseExceptionProcessor()        // lets SaveAsync tell a taken unique value from other errors
    .UseLynxford<Guid>(sp),             // soft delete and audit stamps on every save
    ServiceLifetime.Scoped);

// AppDbContext.OnModelCreating: nothing else
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    modelBuilder.ApplyLynxfordConventions();
}
```

An entity derives from `Entity<TId>` (key and domain events) or `AuditableEntity<TId, TUserId>` (plus who/when
stamps); an app with one common mix declares its own base once
([data-access](decisions/data-access.md)):

```csharp
public abstract class AppEntity : AuditableEntity<Guid, Guid>, ISoftDelete
{
    public DateTime? DeletedAt { get; set; }
}

public class Client : AppEntity { … }
public class AppUser : LynxfordUser { … }   // Lynxford.Identity: a user has a base of its own, and says what to clear in Anonymize()
```

Each entity is configured in its own file next to it — `ClientConfiguration : IEntityTypeConfiguration<Client>` — and
`ApplyConfigurationsFromAssembly` finds every one. `modelBuilder.Entity<T>()` in `OnModelCreating` fails the build
(a banned API, [rules-and-tests](decisions/rules-and-tests.md)).

```csharp
internal sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> b)
    {
        b.Property(c => c.TaxCode).Encrypted();   // cannot be sorted or searched by; CodeHash is for finding it
        // A soft-deleted row keeps its value: leave it out of the unique index, or its code stays taken forever.
        b.HasIndex(c => new { c.CompanyId, c.CodeHash }).IsUnique().HasFilter("[DeletedAt] IS NULL");
    }
}
```

## The pipeline

Every user action is a message sent through one pipeline ([pipeline](decisions/pipeline.md)).

```csharp
// The host (the only project with the generator):
builder.Services.AddMediator((MediatorOptions o) =>
{
    o.ServiceLifetime = ServiceLifetime.Scoped;   // not the library's Singleton
    // Named here, only these are looked at: with Lynxford.Email.Blazor add typeof(LynxEmailJournal), with
    // Lynxford.Notifications.Blazor typeof(LynxNoticeBell), with Lynxford.Timings.Blazor typeof(LynxTimings), or their components find no handlers.
    o.Assemblies = [typeof(CreateClientRequest)];
    o.PipelineBehaviors =
    [
        typeof(TelemetryBehavior<,>),      // time, outcome, slow-call warning; see "Where logs and timings go"
        typeof(AuthorizationBehavior<,>),  // TMessage.Permission
        typeof(CompanyScopeBehavior<,>),   // the app's: the caller belongs to the company the message names
        typeof(ValidationBehavior<,>),     // the request's own rules, then the data rules
    ];
});
var app = typeof(AppDbContext).Assembly;
builder.Services.AddOperationScopes();                           // after AddMediator: a scope per Send, not the circuit's
builder.Services.AddScoped<ICurrentUserId<Guid>, CurrentUserId>();   // below; the audit stamps ask it
builder.Services.AddOperationValidators(app);                    // validators nested in a request only
builder.Services.InstallServices(builder.Configuration, app);   // every ISettings and every feature's IServiceInstaller
builder.Services.AddOperationCache();                            // the last step, after every other: or the app does not start
```

Without `AddOperationScopes`, or without `AuthorizationBehavior` in the list, the app does not start or send: every permission would be
decoration. Handlers are internal, and the generator writes their names into the host, so a project with handlers lets it in:
`<InternalsVisibleTo Include="MyApp.Web" />`.

Every `Send` runs in a DI scope of its own that ends with the call, as an HTTP request would
([pipeline](decisions/pipeline.md)); a message sent from a handler joins its scope. The signed-in
user stays in the circuit's scope, so whatever needs it asks the caller:

```csharp
internal sealed class CurrentUserId(OperationScope scope, IHttpContextAccessor http) : ICurrentUserId<Guid>
{
    public async ValueTask<Guid?> GetAsync(CancellationToken ct)
    {
        var signedIn = scope.FromCaller<AuthenticationStateProvider>();
        try
        {
            var state = await signedIn.GetAuthenticationStateAsync();
            return Guid.TryParse(state.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
        }
        catch (InvalidOperationException)
        {
            // Blazor's provider throws where there is no page: an endpoint or a static page has the request, a background job nobody.
            var user = http.HttpContext?.User;
            return Guid.TryParse(user?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
        }
    }
}
```

`IHttpContextAccessor` needs `AddHttpContextAccessor()`. `IPermissionChecker` and the app's scope step ask the caller the same way. A checker
says no to a permission it does not know: a new operation is then closed until somebody opens it. `IMediator` skips the new scope, so sending through it from a
component throws.

The scope also gives the operation one `AppDbContext`, shared by the scope step, the data rules and the handler
([pipeline](decisions/pipeline.md)). They take it in the constructor; `AddDbContextFactory` has registered
it. The factory is for background services and transactions.

A feature registers its own services next to it, so no central list grows:

```csharp
internal sealed class ClientsInstaller : IServiceInstaller
{
    public void Install(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IPermissionChecker, RolePermissions>();
        services.AddScoped<IDomainEventHandler<ClientSaved>, ResyncObligations>();
    }
}
```

Settings are found the same way ([settings](decisions/settings.md)). The code asks for the interface,
so a test gives any values:

```csharp
public interface ITaxSettings { string Address { get; }  int BatchSize { get; } }

public sealed class TaxSettings : ISettings, ITaxSettings
{
    public static string Section => "Tax";
    public required string Address { get; init; }              // not given: the app does not start and says "Tax:Address is missing"
    [Range(1, 100)] public int BatchSize { get; init; } = 15;
}
```

A component injects `ISender` and nothing else from the application:

```csharp
var result = await Sender.Send(new DeleteClient(client.Id));
```

## A write operation

One file, top to bottom in the order the pipeline runs it.

```csharp
public sealed record CreateClientRequest : IOperation<Result<Guid>>, ICompanyScoped
{
    public static string Permission => Permissions.Clients.Create;

    public required Guid CompanyId { get; init; }      // the page supplies it
    public string? Name { get; set; }                  // the user fills it in: the form binds to it
    public TaxSystem TaxSystem { get; set; } = TaxSystem.Simplified;
    public TaxGroup TaxGroup { get; set; } = TaxGroup.Group3;
    …

    // 1. The request on its own: every broken field at once, no queries.
    internal sealed class Validator : AbstractValidator<CreateClientRequest>
    {
        public Validator()
        {
            RuleFor(x => x.Name).NotEmpty().WithMessage("Name is required.");
            RuleFor(x => x.Director).NotNull().When(x => x.OrgForm != OrgForm.SoleTrader);
        }
    }

    // 2. Against the data: every broken rule at once, only after step 1 passed. ClientChecks is the feature's own class.
    internal sealed class DataRules : DataRules<CreateClientRequest>
    {
        public DataRules(ClientChecks checks)
        {
            Check((r, ct) => checks.CodeIsFreeAsync(r.Code, ct));       // a Failure with the field and the text, or null
            Check((r, ct) => checks.CanBeMainAsync(r.ParentClientId, ct));
        }
    }

    // 3. Build, one save. Access and checks are done; events go out with the save.
    internal sealed class Handler(AppDbContext db)
        : ICommandHandler<CreateClientRequest, Result<Guid>>
    {
        public async ValueTask<Result<Guid>> Handle(CreateClientRequest request, CancellationToken ct)
        {
            var client = request.ToClient();
            db.Clients.Add(client);
            return await db.SaveAsync(ct).Then(() => client.Id);   // a taken unique value or a concurrency clash → Conflict
        }
    }

    // Assignments only: no queries, no rules.
    internal Client ToClient() => new()
    {
        CompanyId = CompanyId,
        Name = Name!.Trim(),
        TaxGroup = TaxSystem == TaxSystem.Simplified ? TaxGroup : TaxGroup.None,   // the page may still hold a hidden choice
        …
    };
}
```

An operation a form fills has properties with `set` and defaults, so nobody passes a row of `false, false, null`. One no form
fills stays short: `public sealed record DeleteClient(Guid ClientId) : IOperation<Result>`
([forms](decisions/forms.md)).

`internal`: the UI sees the request's fields, never the entity, and cannot call the handler past the pipeline.

A validator that is a part of others (`ProfileValidator(OrgForm)`, built by hand with `SetValidator(x => new …)`) is a
top-level class: `AddOperationValidators` registers only the nested ones, so the container never tries to create a
part it has no arguments for. A top-level validator of an operation itself would never run, so the app fails on start and
names it. FluentValidation's own `AddValidatorsFromAssembly` registers both, and the app fails on
start.

A `When` applies to **every** check before it in the chain, not just the last one. A pair with opposite conditions in
one chain silently switches off the first check:

```csharp
// Wrong: NotNull() runs only when both conditions hold, that is never.
RuleFor(p => p.VatNumber).NotNull().When(p => p.PaysVat).Null().When(p => !p.PaysVat);

// Right: one RuleFor per condition, and a test for each side of the pair.
RuleFor(p => p.VatNumber).NotNull().When(p => p.PaysVat);
RuleFor(p => p.VatNumber).Null().When(p => !p.PaysVat);
```

The form checks what the user types with the same request-only validator ([below](#a-form)); the data rules run only in the
pipeline.

An update loads the row fresh, so its row version is the database's own and never clashes. To catch an edit made
while the form was open, the entity is `IVersioned`, the request carries the `RowVersion` the form was loaded with (its
validator requires it), and the handler expects it before changing anything
([data-access](decisions/data-access.md)):

```csharp
var client = await db.Clients.FindOrNotFoundAsync(request.ClientId, "Client not found", ct);
if (!client.IsSuccess) return client.Failure;
db.ExpectVersion(client.Value, request.RowVersion);   // someone saved in between → SaveAsync gives Conflict
client.Value.BankAccount = request.BankAccount;
return await db.SaveAsync(ct).Then(() => client.Value.RowVersion);   // the form keeps the new version
```

The version covers the client with its collections: after `ExpectVersion` a save that changes only the client's contacts
is checked too, and gives the client a new version.

A value taken between the check and the save comes back from the unique index. Say its text there, once, and no handler
has to translate it:

```csharp
builder.HasIndex(c => new { c.CompanyId, c.Code }).IsUnique()
    .HasDuplicateMessage("A client with this code already exists.");   // SaveAsync → Conflict with this text
```

### Domain events

Work that follows a change is raised by the entity and dispatched by the save
([domain-events](decisions/domain-events.md)):

```csharp
// Entity<TId> carries DomainEvents (not mapped; the save empties it). With the interfaces only: IHasDomainEvents.
client.DomainEvents.Add(new ClientSaved(client.CompanyId, client.Id));

public sealed record ClientSaved(Guid CompanyId, Guid ClientId) : IDomainEvent;          // after the save (default)
public sealed record StockReserved(Guid ItemId) : IDomainEvent
{
    public DispatchAt DispatchAt => DispatchAt.BeforeSave;                               // commits together
}
```

```csharp
internal sealed class ResyncObligations(IObligationSync sync, IObligationSyncQueue queue) : IDomainEventHandler<ClientSaved>
{
    public async Task HandleAsync(ClientSaved e, DbContext db, CancellationToken ct)
    {
        if (await sync.ClientAsync(e.CompanyId, e.ClientId, ct) is { IsSuccess: false })
            queue.Company(e.CompanyId);   // work that must not be lost goes to a background job
    }
}
```

`UseLynxford` turns the dispatch on. An app that keeps its own soft delete and audit stamps takes only this part:
`AddDbContextFactory<AppDbContext>((sp, o) => o.UseDomainEvents(sp), ServiceLifetime.Scoped)`.

An `AfterSave` handler runs once the data is committed — inside `ExecuteInTransactionAsync`, when the transaction
commits — and a failing one is logged while the save stands. A `BeforeSave` handler adds its changes to `db`; they are
saved with the rest, and if it fails nothing is saved.

## A form

Packages: `Lynxford.Blazor`; `builder.Services.AddLynxfordBlazor(t => t.CheckFields = "Перевірте:")` once at startup, with the
app's own texts. The rules are the operation's validator, nothing is written twice ([forms](decisions/forms.md)).

```razor
<LynxForm Operation="Build" OnSaved="Close" Reload="ReloadAsync" Reset="FillFromRecord">
    <LynxTextField @bind-Value="command.Title" Label="Title" Required maxlength="200" />
    <LynxTextField @bind-Value="command.Text" Label="Text" Lines="5" />

    <ReaderPicker Selected="command.ReaderIds" />
    <LynxFieldError For="() => command.ReaderIds" Label="Readers" />

    <LynxFormErrors />
    <LynxSubmit>Save</LynxSubmit>
</LynxForm>

@code {
    private UpdateNote command = default!;   // filled in OnInitialized: UpdateNote.From(note)

    // A copy, so typing during the save changes nothing; the version is the record's, which a conflict reloads.
    private IMessage Build() => command with { RowVersion = note.RowVersion };

    // After a conflict (needs <LynxHost /> in the layout, it asks in a dialog): the fresh record and its row version. What the user typed stays in `command`…
    private async Task ReloadAsync() => note = (await Sender.Send(new GetNote(note.Id))).Value ?? note;

    // …unless they choose the saved version.
    private void FillFromRecord() => command = UpdateNote.From(note);
}
```

- `Build` runs on every check: it only builds, and must not throw while a field is still empty.
- The fields bind to the operation itself. A form class of the page's own is for a screen that differs from it: a dialog that
  sends one of several operations, a number typed as text.
- A field bound to the operation finds its errors by itself, a list item too (`command.Contacts[i].Email`). Any other field
  names the property: `For="(UpdateNote o) => o.Title"`. Without either it throws when first shown.
- A data rule names the field by its whole path: `Failure.Validation(text, "Input.Title")`.
- A `LynxTab` inside the form opens by itself when the wrong field is in it. For the app's own tab or folded block there is `LynxFormSection`:
  `<LynxFormSection Visible="tab == 2" OnReveal="() => tab = 2">`.
- `LynxSubmit` is optional. Any button can call `form.SaveAsync()` (through `@ref`) and go on with the result; `OnSaved` is
  only for `LynxSubmit` and Enter:
  `if (await form.SaveAsync() is Result<Guid> { IsSuccess: true } saved) await Sender.Send(new PublishNote(saved.Value));`
- An app's own field inherits `LynxInput<T>` and wraps its input in `LynxFieldFrame`.
- Every other component, and how to restyle them: [blazor.md](blazor.md).

## A read operation

The same shape, without events. A validator is not asked for, but runs when there is one.

```csharp
public sealed record GetClients(Guid CompanyId) : IReadOperation<Result<List<ClientRowDto>>>, ICompanyScoped
{
    public static string Permission => Permissions.Clients.View;

    internal sealed class Handler(AppDbContext db)
        : IQueryHandler<GetClients, Result<List<ClientRowDto>>>
    {
        public async ValueTask<Result<List<ClientRowDto>>> Handle(GetClients query, CancellationToken ct)
        {
            return await db.Clients.AsNoTracking()
                .Where(c => c.CompanyId == query.CompanyId)
                .OrderBy(c => c.Name).ThenBy(c => c.Id)
                .Select(ClientRowDto.Projection)
                .ToListAsync(ct);
        }
    }
}

public sealed record ClientRowDto(Guid Id, string Name, string? ResponsibleName)
{
    internal static Expression<Func<Client, ClientRowDto>> Projection =>
        c => new(c.Id, c.Name, c.Responsible.FullName);
}
```

The projection runs as SQL: only these columns are read, and no entity stays in the tab's memory. It needs navigation
properties (`c.Responsible`), not joins on ids. After a write the page sends its query again: what the screen shows
has one source.

### A slow read

Nothing is cached by itself. A read whose answer takes seconds, from an outside service, says so on its type
([cache](decisions/cache.md)), and its handler does not change:

```csharp
public sealed record GetPayments(Guid ClientId, int Year, int Page) : IReadOperation<Result<PaymentPage>>, IClientScoped, ICached
{
    public static string Permission => "Tax.View";
    public static TimeSpan CacheFor => TimeSpan.FromHours(1);
```

Whoever changes the data forgets the answers, after the save. Inject `OperationCache`:

```csharp
cache.Drop<GetPayments>();                              // the operation, every client
cache.Drop<GetPayments>(r => r.ClientId == clientId);   // one client: a "Refresh" button's operation
cache.Drop<IClientScoped>(r => r.ClientId == clientId); // everything remembered about the client
cache.DropAll();                                        // an administrator's button
```

The key is the request itself, every argument included, and the caller's access is checked before the cache every time. Two
rules: the answer must not depend on who asks, and nobody changes it. A failure is not remembered.

## Repeated queries

What several operations need lives next to the entity, as `IQueryable` extensions named by purpose
([data-access](decisions/data-access.md)):

```csharp
public static class ClientQueries
{
    // What an edit needs loaded. Include is written only here; reads use a projection instead.
    public static IQueryable<Client> ForEdit(this IQueryable<Client> clients) => clients
        .Include(c => c.Contacts)
        .Include(c => c.Codifiers)
        .AsSplitQuery();   // several collections: one query each, not a cartesian product

    public static IQueryable<Client> VisibleTo(this IQueryable<Client> clients, CompanyCaller caller) =>
        caller.SeesAll ? clients : clients.Where(c => c.ResponsibleId == caller.MemberId);
}
```

A handler loads what it changes in the operation's context, and "not found" is one line (`FirstOrNotFoundAsync(predicate)` for
a lookup by something other than the key):

```csharp
var found = await db.Clients.ForEdit().VisibleTo(CompanyScope.Caller)
    .FindOrNotFoundAsync(request.ClientId, "Client not found.", ct);
if (!found.IsSuccess) return found.Failure;
request.ApplyTo(found.Value);
```

A list filter owns its query, so the grid and its export apply the same one:

```csharp
public sealed record ClientFilter(string? Code, ClientListView View)
{
    internal IQueryable<Client> Apply(IQueryable<Client> clients, CompanyCaller caller, DateTime todayStart) => clients
        .WhereIf(View == ClientListView.Mine, c => c.ResponsibleId == caller.MemberId)
        .WhereIf(View == ClientListView.Today, c => c.CreatedAt >= todayStart)
        .WhereIf(Code is not null, c => c.CodeHash == FieldEncryption.Keys.LookupHash("client-code", Code!));   // encrypted: search the hash
}
```

"Today" comes in as a value from `TimeProvider`; a filter never reads the clock itself.

## Transactions

`SaveChanges` is already one transaction; most operations need nothing more. When several saves must succeed together:

```csharp
var result = await dbFactory.ExecuteInTransactionAsync(async Task<Result<Guid>> (db, ct) => { … });
```

It commits only on success and gives each retry a fresh context. With retries on, the action must be safe to run
twice: a connection lost during the commit can retry an attempt that did commit. Write the lambda's return type out
when it returns a value or a `Failure`, so C# knows which result is meant.

## Where logs and timings go

Every operation is timed. `Lynxford.Timings` keeps the times in the app's own database
([timings](decisions/timings.md)):

```csharp
builder.Services.AddOperationTimings<AppDbContext, Guid>();   // o => o.KeepTotalsFor = … to change the 90 and 30 days
modelBuilder.ApplyLynxfordTimings();                          // OnModelCreating, before ApplyLynxfordConventions; then a migration
```

Once a minute it writes the totals per hour, and each slow or throwing call with its user (20 per operation an hour). `OperationTimings` reads them, from an
operation with an administrator's permission:

```csharp
var summary = await timings.GetSummaryAsync(from, to, ct);         // calls, average, 95%, slowest; the most expensive first
var hours = await timings.GetPeriodsAsync(from, to, TimeSpan.FromHours(1), ct);   // all operations hour by hour, for a chart
var problems = await timings.GetProblemsAsync(from, to, 100, ct);  // when, what, how long, who
```

The page for it is ready, in `Lynxford.Timings.Blazor` (on top of [Lynxford.Blazor](blazor.md)):

```csharp
o.Assemblies = [typeof(CreateClientRequest), typeof(LynxTimings)];   // in AddMediator: its handler is in the package
builder.Services.AddLynxfordTimingsBlazor();                         // the days begin in the time zone of AddLynxfordBlazor
```

```razor
@* lynx-timings.css is linked after lynx.css: _content/Lynxford.Timings.Blazor/lynx-timings.css *@
<LynxTimings UserNames="FindNamesAsync" />
```

It asks `IPermissionChecker` for `TimingsPermissions.Read`. `UserNames` gets the ids of those whose calls were slow or broke and answers with
their names; without it the page shows ids.

Logs go outside the app, without the text of SQL commands, which would be nearly every line:

```json
"Logging": { "LogLevel": { "Default": "Information", "Microsoft.EntityFrameworkCore": "Warning" } }
```

Only an app that also wants a trace of each operation, with room for it in its plan, connects OpenTelemetry. With Sentry:

```csharp
// Sentry.AspNetCore, Sentry.OpenTelemetry.Exporter, OpenTelemetry.Extensions.Hosting, OpenTelemetry.Instrumentation.AspNetCore,
// OpenTelemetry.Exporter.OpenTelemetryProtocol (named to get a fresh version: Sentry 7.1 asks for one with a known vulnerability)
builder.WebHost.UseSentry(o => { o.Dsn = dsn; o.EnableLogs = true; o.UseOtlp(); });   // UseOtlp: OpenTelemetry makes the spans
if (dsn.Length > 0)
    builder.Services.AddOpenTelemetry().WithTracing(t => t
        .AddSource(OperationTelemetry.Name)                   // one span per operation: its time and outcome
        .AddAspNetCoreInstrumentation(o =>
        {
            o.EnableAspNetCoreSignalRSupport = false;         // several spans per click that say nothing
            o.Filter = http => !http.Request.Path.StartsWithSegments("/_blazor");   // one request as long as the tab is open
        })
        .AddSentryOtlpExporter(dsn));
```

`operation.outcome` says how each operation ended, `operation.cached` whether the cache answered.

## Several servers

One server needs nothing of this. With two, or with a container that is replaced:

- **Data Protection keys** in one place that lasts, for all servers: sign-in cookies and the letters of `Lynxford.Email` are sealed with
  them. `AddDataProtection().SetApplicationName("shop").PersistKeysTo…`, not in the database the letters are in.
- **One user stays on one server** (session affinity): a Blazor Server tab lives in the memory of the server that opened it.
- **`OperationCache` is per server**: a drop on one leaves the answers of the others until their time ends. Keep `CacheFor` short.
- **The per-IP sign-in limit** is counted by each server on its own, so two servers let twice as many tries through.
- `Lynxford.Timings` and `Lynxford.Email` are made for it: the totals add up in the database, a letter is taken by one server.
- **`LiveSignals` is per server**: a page on another one shows a new notice at its next load. The notice itself is in the database.

## Texts in the user's language

The packages speak English. An app in another language adds one file, `LynxfordStrings.resx`, for all of them, and names it at startup
([texts](decisions/texts.md)):

```csharp
LynxfordTexts.Use(new ResourceManager("MyApp.LynxfordStrings", typeof(Program).Assembly));   // namespace and folders, then the file
```

It holds only the keys the app wants to change; the rest stays English. The keys are in the `Texts.resx` of each package under
[src](../src):

| Key | English |
|---|---|
| `Lynxford.Concurrency` | Someone else changed this record. Reload it and try again. |
| `Lynxford.Blazor.CheckFields` | Check: |

With one language the words go into `LynxfordStrings.resx` itself. With several, `LynxfordStrings.uk.resx` lies beside it and is chosen by
`CurrentUICulture`, for each user when the app calls `UseRequestLocalization`.

## The architecture tests

```csharp
public class ConventionTests
{
    private static readonly Assembly App = typeof(AppDbContext).Assembly;

    [Fact] public void Every_request_has_a_validator() => LynxfordConventions.EveryRequestHasAValidator(App);
    [Fact] public void Services_never_return_entities() => LynxfordConventions.ServicesNeverReturnEntities(App, typeof(AppDbContext));
    [Fact] public void Operations_never_return_entities() => LynxfordConventions.OperationsNeverReturnEntities(App, typeof(AppDbContext));
    [Fact] public void Components_never_hold_a_db_context() => LynxfordConventions.ComponentsDoNotInjectDbContext(typeof(MainLayout).Assembly);
    [Fact] public void Clients_take_no_outside_sdk() => LynxfordConventions.DoesNotDependOn(App, "MyApp.Clients", "Azure", "System.Net.Http");
    [Fact] public void Suppressions_say_why() => LynxfordConventions.SuppressionsSayWhy(Folder("../../src"));
    [Fact] public void Every_message_is_an_operation() => LynxfordConventions.EveryMessageIsAnOperation(App);
    [Fact] public void Handlers_are_internal() => LynxfordConventions.HandlersAreInternal(App);
    [Fact] public void Every_domain_event_has_a_handler() => LynxfordConventions.EveryDomainEventHasAHandler(App);
    [Fact] public void Every_DbSet_is_an_entity() => LynxfordConventions.EveryDbSetIsAnEntity(typeof(AppDbContext));
    [Fact] public void Texts_are_translated() => LynxfordConventions.TextsAreTranslated(new("MyApp.LynxfordStrings", typeof(MainLayout).Assembly));

    // A folder next to this file, found from its path at compile time.
    private static string Folder(string relative, [CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, relative));
}
```

`EveryRequestHasAValidator` asks for a validator or data rules on every operation that changes something and takes a text, a number, a
date, a list or a class. `DeleteClient(Guid ClientId)` needs none. One that has nothing to check all the same is named in the call.

A test of an operation checks its result in one line, without `!`; a wrong outcome shows the failure that came instead:

```csharp
var id = (await sender.Send(new CreateClientRequest(…))).ShouldSucceed();
(await sender.Send(new DeleteClient(id))).ShouldFail(FailureKind.Forbidden);
Assert.Contains("taken", result.ShouldFail(FailureKind.Conflict, FailureCodes.Duplicate).Message);
```

A real test of the container is worth one more line: `new ServiceProviderOptions { ValidateOnBuild = true,
ValidateScopes = true }` on the app's service collection finds a missing registration and a scoped service held by a
singleton (data rules take the operation's context, so they are scoped).
