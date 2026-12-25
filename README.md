# Lynxford

Small, readable building blocks for .NET apps — the base you start every project from.

| Package | What it gives |
|---|---|
| `Lynxford.Core` | `Result` / `Failure`: expected failures as values, not exceptions; every broken field at once; `ToFailure()` for a FluentValidation result |
| `Lynxford.Data` | EF Core: `Entity` / `AuditableEntity` bases, audit stamps, soft delete, row versions, encrypted columns, child-collection sync, `SaveAsync`, transactions that commit on success, domain events dispatched by the save, `WhereIf`, `FindOrNotFoundAsync` |
| `Lynxford.Identity` | ASP.NET Core Identity: `LynxfordUser` (Guid key, audit stamps), the platform role `Admin` and the app's roles, seeded with ids from their names; sign-in that keeps a blocked user out and never tells whether an account exists, two-factor by emailed code, Google by `sub`, anonymizing delete, impersonation, a per-IP sign-in limit |
| `Lynxford.Operations` | One pipeline for every user action: permission on the type, the request's own rules then the data rules, telemetry; a cache for the reads that ask for it; feature installers and settings, found and checked at startup |
| `Lynxford.Blazor` | Blazor Server components ([list](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/blazor.md)): `LynxForm` sends an operation, shows each error under its field, goes to the first wrong one, asks whose version to keep after a conflict; fields, dialogs, menus, messages, tables, a board, parts of a page that load by themselves, themes |
| `Lynxford.Email` | Letters as `.razor` components ([how](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/email.md)): saved together with the data, sent by Hangfire with retries, kept in an encrypted journal; the mail service is one class of yours |
| `Lynxford.Email.Blazor` | Two admin components: a gallery of every letter exactly as it is sent, and the journal of who got what, with every attempt |
| `Lynxford.Notifications` | Notices inside the app ([how](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/notifications.md)): saved together with the data, one for each matter, read by each person or by one for all; every user chooses what to get. And a live signal for any part of a page |
| `Lynxford.Notifications.Blazor` | The bell, the list, the personal settings, and `LynxLive`, which keeps any part of a page up to date |
| `Lynxford.Timings` | How long every operation takes, in the app's own database: totals per hour, and each slow or broken call on its own |
| `Lynxford.Timings.Blazor` | The admin page for them: charts of durations and counts, what takes the time, what is slow or breaks, when and for whom |
| `Lynxford.Rules` | The rules: Microsoft's analyzers switched on and failing the build, plus banned APIs |
| `Lynxford.Conventions` | The conventions as one-line architecture tests; `ShouldSucceed` / `ShouldFail` for a `Result` |

How to write an operation: [docs/guide.md](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/guide.md). Every rule and its source: [docs/rules.md](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/rules.md).
Why things are the way they are: [docs/decisions](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/decisions/README.md).

## Install

.NET 10. Each package on its own, all of one version:

```
dotnet add package Lynxford.Core
```

What goes into which project, and the first lines of `Program.cs`: [the guide](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/guide.md#set-up). `Lynxford.Email` also needs
[Hangfire](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/email.md#set-up), `Lynxford.Blazor` [its stylesheet and a line in the layout](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/blazor.md#set-up).

## Lynxford.Core

### Expected failure vs bug

- **Expected failure** — not found, no access, a business rule says no, someone saved first. The caller must handle
  it, so it is a return value: `Result` or `Result<T>`.
- **Bug or outage** — null reference, database down. Nobody can handle it on the spot, so it stays an exception and
  goes up to one place that logs it.

An action never catches an exception just to turn it into a `Failure`. The one exception to that: an exception that
*means* an expected failure, like `DbUpdateConcurrencyException` → `Failure.Conflict(...)`.

### Writing an action

```csharp
public async Task<Result<ClientDto>> GetAsync(Guid id, CancellationToken ct)
{
    var client = await db.Clients.FindAsync([id], ct);
    if (client is null) return Failure.NotFound("Client not found");

    return client.ToDto();
}
```

A value and a `Failure` both convert to the result. C# allows no conversion from an interface type, so a value typed
as an interface goes through `Ok`: `Result.Ok<IReadOnlyList<X>>(list)`.

Passing a failure up:

```csharp
var access = await CheckAccessAsync(companyId, ct);
if (!access.IsSuccess) return access.Failure;
```

After `IsSuccess` the compiler knows which side is set: `Value` when true, `Failure` when false. No `!`, no `?.`.

### Kinds

| `FailureKind` | Means | Typical UI |
|---|---|---|
| `Validation` | Input is wrong (`Errors` names every field) | Message under each field |
| `Business` | A rule forbids it | Inline message |
| `NotFound` | No such thing | Inline message or redirect |
| `Forbidden` | Not allowed | Inline message |
| `Conflict` | Changed by someone else | "Reload and try again" |

The UI decides by `Kind`, never by parsing `Message`. `Message` is text for the user. `Code` tells two failures of one
kind apart when a caller must — Lynxford's own are in `FailureCodes` (`Lynxford.Concurrency`, `Lynxford.Duplicate`,
`Lynxford.PermissionDenied`), those of the letters in `EmailFailureCodes`, so an app can show its own text for them.

### In Blazor Server: no nested `try`, and the circuit survives

An unhandled exception in Blazor Server ends the whole circuit, not one request. Every kind of error has exactly one
handler, so pages never need their own `try`:

| What happened | Who handles it |
|---|---|
| Expected failure | `LynxForm`, `LynxLoad`, `LynxTable` show it in place, `LynxActions` as a message |
| Exception in an operation | The same four: logged, the user reads "something went wrong", the page stays ([pages](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/decisions/pages.md)) |
| Exception in the page's code after a click, a drop or a save | `LynxButton`, `LynxMenuItem`, `LynxForm`, `LynxTable`, `LynxFiles`, `LynxBoard`, `LynxScheduler`: logged, a message, and what was typed stays |
| Exception while rendering, or in a plain `<button @onclick>` | `<LynxErrorBoundary>` around `@Body` in the layout: a message in place of the page; every dialog has its own |
| Exception in an outside event (timer, signal) | `ComponentBase.DispatchExceptionAsync`, which routes it to the boundary |
| JS interop | A local `catch (JSException)` — the one place a page catches |

Those handlers, and the few places in the packages where one failure must not take others along (a letter, a domain event), are the only code
that catches every exception; each says why in its `#pragma warning disable CA1031`.
App code never needs one.

A page then reads:

```csharp
await Actions.RunAsync(new DeleteOrder(id), "The order is deleted.");
await orders.ReloadAsync();
```

A form has not even that: see [the guide](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/guide.md#a-form). All the components: [docs/blazor.md](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/blazor.md).

## Lynxford.Data

No repository, no unit of work: handlers take the `DbContext` directly, and background services an `IDbContextFactory<T>`. Lynxford adds what every project rewrites —
an entity takes only the interfaces it needs:

| Interface | On save |
|---|---|
| `IAuditable<TUserId>` | `CreatedAt/By` on insert, `UpdatedAt/By` on every change — an owned value's too; a child entity stamps itself |
| `ISoftDelete` | `Remove()` sets `DeletedAt` instead; queries skip deleted rows |

History of a row is not Lynxford's job: use SQL Server temporal tables when you need it
([why](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/decisions/data-access.md)).

`TUserId` is the user id's type: `Guid`, `int`, `long`.

### Setup

```csharp
// 1. Who is signed in — the app knows, Lynxford asks. Required: UseLynxford throws without it.
//    A background job registers one that returns null ("the system").
services.AddScoped<ICurrentUserId<Guid>, CurrentUserId>();

// 2. The interceptor. Scoped, because the current user is scoped (a circuit, a request, a job)
//    No pooling (AddDbContextPool, AddPooledDbContextFactory): a pool shares one user between scopes.
//    UseLynxford throws when it gets the root provider (a singleton or pooled factory).
services.AddDbContextFactory<AppDbContext>(
    (sp, options) => options.UseSqlServer(connectionString).UseExceptionProcessor().UseLynxford<Guid>(sp),
    ServiceLifetime.Scoped);

// 3. Last line of OnModelCreating
modelBuilder.ApplyLynxfordConventions();
```

`UseLynxford` also adds a query guard: it refuses queries that would silently go wrong on encrypted columns (below) and
`ExecuteDelete` on a soft-deleted entity.

### Rules worth knowing

- **Save with `SaveChangesAsync` only.** The current user is read asynchronously; `SaveChanges` throws.
- **`ExecuteUpdate` bypasses all of it** — no stamps. It goes straight to SQL. `ExecuteDelete` on an `ISoftDelete`
  entity is refused, since it would remove the rows for good; on any other entity it deletes as usual.
- **Children of a soft-deleted entity follow your map.** Removing the parent cascades to the children EF tracks:
  an `ISoftDelete` child is soft-deleted with it, any other child is deleted for good (cascade, EF's default for a
  required link) or blocks the removal (`OnDelete(DeleteBehavior.Restrict)`). Children that are not loaded stay as
  they are. To keep a child's rows, make the child `ISoftDelete` too.
- **A deleted row still holds its unique values.** Give a unique index on an `ISoftDelete` entity a filter —
  `.HasFilter("[DeletedAt] IS NULL")` — or a deleted client's code can never be used again.
- **`ISoftDelete` goes on the root entity.** On a derived type whose base is not `ISoftDelete`, or on an owned type,
  `ApplyLynxfordConventions` throws: the deleted rows could not be hidden.
- **A form cannot undelete.** An entity attached with `Update` keeps the row's `DeletedAt`; to restore, load the row
  (`IgnoreQueryFilters`) and set `DeletedAt = null`.
- **Deleted rows:** `db.Clients.IgnoreQueryFilters([ISoftDelete.FilterName])`. The filter is named, so your own
  filters (a tenant, say) keep working next to it.

### Saving

```csharp
return await db.SaveAsync(ct);                         // Result
return await db.SaveAsync(ct).Then(() => client.Id);   // Result<Guid>: the id once saved, or the failure
```

`Then` reads the value after the save, so it may be what the save set (a new row version). It is for the last line only:
a step that can fail keeps its own early return.

Someone else changed the row first → `Conflict` with code `Lynxford.Concurrency`. A unique value already taken →
`Conflict` with code `Lynxford.Duplicate` (needs `UseExceptionProcessor()` from `EntityFrameworkCore.Exceptions.SqlServer`
or the package for your database, called before `UseLynxford` — which throws without it). Any other save error is a bug and is thrown.

An edit made while a form was open: the entity is `IVersioned` (SQL Server `rowversion`, set by the database), the
form keeps the `RowVersion` it was loaded with, and the update calls `db.ExpectVersion(client, request.RowVersion)`
before changing the entity. If someone saved in between, `SaveAsync` gives `Conflict` with code `Lynxford.Concurrency`.

### Encrypted columns

```csharp
// Startup, before the first query: keys by version (the highest encrypts) and a separate key for lookup hashes
FieldEncryption.Configure(new FieldKeys(
    new Dictionary<int, byte[]> { [1] = Convert.FromBase64String(config["Encryption:Key1"]!) },
    Convert.FromBase64String(config["Encryption:LookupKey"]!)));

// The entity's configuration. Every value is sealed under its label, by default the path to the property ("Client.Name")
b.Property(c => c.Name).Encrypted();
b.Property(c => c.Code).Encrypted("Client.TaxCode");   // renamed from TaxCode: old rows open only under the old label
b.HasIndex(c => new { c.CompanyId, c.CodeHash }).IsUnique().HasFilter("[DeletedAt] IS NULL");   // the filter for ISoftDelete

// Finding by an encrypted value goes through its hash, kept in a plain column
client.CodeHash = FieldEncryption.Keys.LookupHash("client-code", client.Code);
var taken = await db.Clients.AnyAsync(c => c.CodeHash == hash, ct);
```

AES-256-GCM, `string` / `bool` / `long` / `DateOnly`. Reads decrypt, projections included. A query may read an
encrypted column as it is or check it for `null`; one that filters, sorts, groups or computes with it (`p.Name.Length`,
`p.Phone ?? ""`) throws — it would otherwise match nothing, because the same value is stored differently every time. To change a key, add the next version: new saves use it, old rows still open.
[Why it is built this way](https://github.com/Lynxford-dev/Lynxford/blob/main/docs/decisions/encryption.md).

### Transactions

```csharp
return await dbFactory.ExecuteInTransactionAsync(async Task<Result> (db, ct) =>
{
    // ...two saves that must succeed together
    if (conflict) return Failure.Conflict("Changed by someone else");   // rolled back, saves included
    return Result.Ok();                                                  // committed
}, ct);
```

A retry by the provider's execution strategy gets a fresh context, so a half-done attempt never leaks into the next.
A retry runs the whole action again — and when the connection drops during the commit, an attempt that did commit can
be retried. So with retries on (`EnableRetryOnFailure`), the action must be safe to run twice.
Write the lambda's return type out (`async Task<Result<Guid>> (db, ct) =>`) when it returns a value or a `Failure`.

### Syncing a child collection

```csharp
client.Contacts.SyncWith(input.Contacts,
    entityKey: c => c.Id, itemKey: i => i.Id,
    create: i => new Contact { Name = i.Name },
    update: (c, i) => c.Name = i.Name);
```

Removed, matched and new items in one call. A removed child is deleted on save — softly, if it is `ISoftDelete` —
when its link to the parent is required. With an optional link EF only clears the child's foreign key and keeps the
row; make the link required, or `db.Remove` the child yourself, if such children should go.

## Lynxford.Identity

The app's user derives from `LynxfordUser`: an `IdentityUser<Guid>` with audit stamps, which a user could not get from
`AuditableEntity`. The app's own fields go on its user.

```csharp
public class User : LynxfordUser
{
    public string? FirstName { get; set; }
    protected override void Anonymize() => FirstName = null;   // what else goes when the user is deleted
}

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<User, IdentityRole<Guid>, Guid>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyLynxfordIdentity("Support");   // LynxfordRoles.Admin plus the app's own roles
        builder.ApplyLynxfordConventions();
    }
}
```

The roles land in the migration. A role's id comes from its name, so nobody writes Guids by hand and every build seeds
the same rows. Changing an existing database's role ids is a migration to write by hand: EF would delete the old role,
and with it every user's membership.

```csharp
builder.Services.AddIdentity<User, IdentityRole<Guid>>().AddEntityFrameworkStores<AppDbContext>().AddLynxford<User>();
```

`AddLynxford` adds the sign-in rules. A user with `BlockedAt` set cannot sign in by any route: password, two-factor,
external login, or a direct `SignInAsync` after an email confirmation. Their open sessions end within a minute, a tab that is already
open [too](#open-tabs). A wrong
password always counts towards lockout, even where a page passes `lockoutOnFailure: false`.

A password sign-in never tells a stranger whether an account exists. The password is checked first, and a wrong one is
`Failed` whatever the account's state. An unknown email costs the same password hash as a real one. Only someone with
the right password sees `NotAllowed` (blocked, unconfirmed), and that is the owner, so the page can say why. While the
account is locked out after wrong passwords, every password gets `Failed`, the right one too, or guessing would go on
through the lockout: the failure message should mention that the account may be locked for a few minutes.

Two-factor by an emailed code: `GenerateTwoFactorTokenAsync(user, LynxfordTokenProviders.EmailCode)` makes a 6-digit
code that lives 10 to 15 minutes and dies with a new security stamp; `TwoFactorSignInAsync(EmailCode, code, ...)` takes
it. A role can count only with two-factor on, as a setting:

```csharp
.AddLynxford<User>(o => o.RolesThatNeedTwoFactor.Add(LynxfordRoles.Admin));   // an admin without 2FA is a plain user
```

`o.SkipTwoFactor = true` turns two-factor off for the whole app: nobody is asked for a code, and those roles count. To have it
off only on a developer's machine, take the value from `appsettings.Development.json`.

Every page that takes a password, a code or an email gets a per-IP limit, 30 requests per 15 minutes by default:

```csharp
[EnableRateLimiting(LynxfordRateLimits.SignIn)]   // on the page; app.UseRateLimiter() in Program.cs
public class LoginModel : PageModel { … }
```

Behind a proxy (Cloudflare, a load balancer), set up forwarded headers first, or every client shares the proxy's IP.

Google and other providers: the account is found by the provider's own id, never by the email.

```csharp
var info = await signIn.GetExternalLoginInfoAsync();
var outcome = await signIn.ExternalSignInAsync(info!, (email, google) => new User { FirstName = google.FindFirstValue(ClaimTypes.GivenName) });
// takenOver: (user, google) => … corrects the name in an unconfirmed account someone else had registered for this email
// SignedIn, RequiresTwoFactor, NotAllowed, EmailNotVerified, SignInToLink, Failed — the page picks where to go
```

A first sign-in trusts the email only when the provider vouches for it. For Google, map the claim:
`o.ClaimActions.MapJsonKey("email_verified", "email_verified")`. If a confirmed account already has that email, the
owner signs in and links Google from their own page: linking it here would hand the account to whoever controls the
Google account.

An admin can work as another user, from a plain endpoint (only a request can rewrite the cookie). Who may do it, and
the log of it, are the app's:

```csharp
var started = await signIn.StartImpersonationAsync(admin, target, admin.FirstName);   // Failure for an admin, blocked or deleted target
var back = await signIn.StopImpersonationAsync();                     // the admin is themselves again (or signed out if blocked)
User.ImpersonatorId();                                                // who is behind this session, for a banner
await signIn.SignOutEverywhereAsync();                                // every session of this user ends within a minute, open tabs too
```

`UserManager.DeleteAsync` does not remove the row. It anonymizes the user: the name and email become
`deleted-{id}@deleted.invalid`, the password, phone, logins, roles, claims, tokens and passkeys go, open sessions end ([open tabs](#open-tabs)), and
`DeletedAt` is set. The row stays, so `CreatedBy` and the history still point somewhere, and the email and the Google
account are free to sign up with again. It is one save, together with what the app changed in the same context. The app says in `Anonymize` which fields of its own to clear; without it the class does not compile:

```csharp
public class User : LynxfordUser
{
    public string? FirstName { get; set; }
    protected override void Anonymize() => FirstName = null;
}
```

What lies outside the user's row is the app's to clear. The journal of `Lynxford.Email` keeps the address a letter went to until the
letter is deleted by age, 90 days by default (`KeepFor`).

### Open tabs

An open Blazor Server tab makes no requests, so the check of the cookie never runs for it. `AddLynxford` checks such tabs itself, as often:
a user blocked, deleted or signed out everywhere becomes nobody in the tab, and `AuthorizeView` and the permission checks say no. An app
that registers an `AuthenticationStateProvider` of its own keeps it, and then the check is its own too.

## License

MIT
