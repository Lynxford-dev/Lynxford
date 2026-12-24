# Lynxford.Email

Letters written as `.razor` components, sent in the background with retries, every one in a journal. The reasons are in
[email](decisions/email.md); a working app is
`samples/Lynxford.Email.Demo` (`dotnet run`, no Docker needed).

## Set-up

```csharp
builder.Services.AddDbContextFactory<AppDbContext>((sp, o) => o.UseSqlServer(…).UseDomainEvents(sp), ServiceLifetime.Scoped);
builder.Services.AddHangfire(o => o.UseSqlServerStorage(…));
builder.Services.AddHangfireServer();
builder.Services.AddDataProtection().PersistKeysToFileSystem(new("/keys"));   // or a vault; keep them, and not in this database

builder.Services.InstallServices(builder.Configuration, typeof(Program).Assembly);   // finds MailSettings, below
builder.Services.AddLynxfordEmail<AppDbContext>(o => o.Theme = new() { … }, typeof(Program).Assembly);   // where the letters are
builder.Services.AddTransient<IEmailTransport, SmtpTransport>();             // your class, below
```

The addresses come from the configuration, through a class of yours that implements `IEmailSettings`
([settings](decisions/settings.md)); what your transport needs may live in the same class:

```csharp
internal sealed class MailSettings : ISettings, IEmailSettings, ISmtpSettings
{
    public static string Section => "Mail";
    public required string From { get; init; }          // "The Shop <no-reply@example.com>"
    public string? RedirectAllTo { get; init; }         // everywhere except production
    public required string Host { get; init; }          // ISmtpSettings: your own interface
}
```

The keys open every letter in the journal. In the same database they would travel with every copy of it, and the copy would open the codes and
links by itself. In production the app warns at its start when nothing says where the keys are.

In the context: `modelBuilder.ApplyLynxfordEmail();`, then a migration. It adds three tables in the schema `email`. If something is
missing (a transport, the sender's address, the tables, domain events, a letter's view) the app says so at its start.

| `IEmailSettings` | Default |
|---|---|
| `From` | required |
| `ReplyTo` | the sender |
| `RedirectAllTo` | none: letters go to their real addresses. Outside of production the app does not start without it |
| `AllowRealAddresses` | `false`; `true` lets an app outside of production write to real people |

| Option of `AddLynxfordEmail` | Default |
|---|---|
| `KeepFor` | 90 days; `TimeSpan.MaxValue` is for ever |
| `RetryDelays` | 1 min, 5 min, 15 min, 1 h, 3 h, 8 h |
| `Queue` | the common Hangfire queue; with one of its own, `AddHangfireServer(o => o.Queues = ["letters", "default"])` |
| `Theme` | colours, font and corner radius of the letters |

Where test letters go, in `appsettings.Development.json` or the user secrets: `{ "Mail": { "RedirectAllTo": "me@example.com" } }`. The real
address is put into the subject. Letters that were already waiting go there too, so a copy of
the production database writes to nobody else.

## A letter

One file in `Letters/`. The folder is a habit: letters are found by type in the assemblies given above, nothing is registered.

```razor
@* RepairReadyEmail.razor *@
@attribute [Display(Name = "The bike is ready", Description = "A mechanic closes the repair", GroupName = "Repairs")]
@implements ILetter<RepairReadyEmail>

<LetterLayout Title="@($"{Bike} is ready")" Preheader="Pick it up today">
    <LetterText>Hello, @Customer.</LetterText>
    <LetterButton Url="@Link">See the repair</LetterButton>
</LetterLayout>

@code {
    public required string Customer { get; init; }
    public required string Bike { get; init; }
    public required string Link { get; init; }

    public string Subject => $"{Bike} is ready to ride";

    public static IReadOnlyList<RepairReadyEmail> Samples { get; } =
        [new() { Customer = "Olena", Bike = "Trek Domane", Link = "https://example.com/repairs/1042" }];
}
```

Without a `Name` in `[Display]` the app does not start. The letter only shows what it was given: `@inject` is refused at the start, and `OnInitialized` and the other lifecycle methods do not run. A letter
that has to live without Blazor, or whose view needs a service, is two files: a record `RepairReady : ILetter<RepairReady>` and a view
with `@inherits LetterView<RepairReady>`, which reads `@Letter.Bike`.

Four more properties when they are needed: `ValidFor` (after this time it is not sent: a code, a link), `Cooldown` (the same letter to
the same address not more often than this), `Purpose` (a letter that serves several things, a code to sign in and a code to change the
password, has a cooldown for each) and `KeepContent`.

**`KeepContent => false`: the journal does not keep what is written in it.** Nobody sees the subject or the text there, both are erased as
soon as the letter is sent or given up, and it cannot be sent again; who got it, when and whether it arrived stays. It is the default for a
letter with `ValidFor`, because what expires is a code or a link that lets somebody in. Set it by hand when that guess is wrong either way:
a reset link without `ValidFor` needs `false`, an offer valid for a week can say `true`.

Blocks: `LetterLayout`, `LetterText`, `LetterButton`, `LetterLink`, `LetterCode`, `LetterRows` / `LetterRow`, `LetterImage`; `HtmlOnly` and
`TextOnly` for what belongs to one part only. Put the logo and the address into a frame of your own once, as the demo's
`WorkshopLetter.razor` does.

## Sending

`letters` is an `ILetterSender` from the constructor.

```csharp
var queued = await letters.SendAsync(user.Email, new RepairReadyEmail { … });     // on its own

db.Repairs.Add(repair);                                                   // together with the data
var queued = await letters.SendWithSaveAsync(db, user.Email, new RepairReadyEmail { … });
if (!queued.IsSuccess) return queued.Failure;
await db.SaveChangesAsync(ct);
```

`Result` says no when the address is not one, or the cooldown has not passed (`EmailFailureCodes.TooSoon`). On a page anybody can open
("forgot the password?") do not show that: it tells whether the account exists.

## The mail service

Return the service's id when it took the letter, a `Failure` when it never will, and let everything else throw: it is tried again.
When the app cannot learn or write down whether a letter went out, it is sent once more and then given up: two copies at most.

**SMTP**: the whole class is `samples/Lynxford.Email.Demo/Mail/SmtpTransport.cs`; the demo's `MailServiceSwitch` in it plays an outage, leave it out.

**Azure Communication Services** (a sketch, not run here; check it against the SDK you install):

```csharp
internal sealed class AzureTransport(EmailClient client) : IEmailTransport
{
    public async Task<Result<string>> SendAsync(OutgoingEmail email, CancellationToken ct)
    {
        var message = new EmailMessage(email.From.Address, email.To, new EmailContent(email.Subject) { Html = email.Html, PlainText = email.Text });
        foreach (var p in email.Pictures)
            message.Attachments.Add(new EmailAttachment(p.Id, p.ContentType, BinaryData.FromBytes(p.Content)) { ContentId = p.Id });
        try
        {
            return (await client.SendAsync(WaitUntil.Started, message, ct)).Id;
        }
        catch (RequestFailedException e) when (e.Status == 400)
        {
            return Failure.Business(e.Message);   // the letter itself is wrong: no use to try again
        }
    }
}
```

A service that reports deliveries (a webhook) calls `IEmailJournal.ReportAsync(providerId, delivered, details)`; without it a letter
stays `Sent`.

## The admin pages

`Lynxford.Email.Blazor`, on top of [Lynxford.Blazor](blazor.md). Their handlers are in the package, so `AddMediator` names it too:
`o.Assemblies = [typeof(CreateClientRequest), typeof(LynxEmailJournal)]`.

```csharp
builder.Services.AddLynxfordEmailBlazor(t => t.SendAgain = "Надіслати ще раз");   // or in the app's file of texts
```

```html
<link rel="stylesheet" href="@Assets["_content/Lynxford.Email.Blazor/lynx-email.css"]" />   <!-- after lynx.css -->
```

```razor
<div style="height: 80vh"><LynxLetterGallery SampleAddress="@myAddress" /></div>
<div style="height: 80vh"><LynxEmailJournal /></div>
```

They ask `IPermissionChecker` for three permissions, and the app does not start without `AuthorizationBehavior` in its pipeline:

| | |
|---|---|
| `EmailPermissions.Samples` | The gallery. Made-up data only. |
| `EmailPermissions.Read` | The journal: people's addresses, and the text of the letters that are kept. |
| `EmailPermissions.Send` | Send a letter again, and samples to any address. |

Codes and reset links are not in the journal as long as their letters say so (`KeepContent`, above). A letter that lets somebody in and
is kept by mistake makes `Read` as good as access to that person's account.

**Coming from a version without `KeepContent`:** add a migration (two columns, `KeepContent` and `FoundAt`). EF fills it with `false`, so the letters
already in the journal are hidden. Give `EmailPermissions.Samples` to those who used the gallery.

## What else keeps addresses

- **The Hangfire dashboard** shows a letter's id, never its address or text. It is open only to local requests until the app gives it an
  `IDashboardAuthorizationFilter`; whoever gets in can start and delete jobs, so give it to administrators only.
- **The journal** keeps the address of a user who has been deleted until the letter's `KeepFor` ends.

## A test for every letter

```csharp
foreach (var letter in catalog.Letters)
    for (var i = 0; i < letter.Samples; i++)
        Assert.True((await catalog.RenderSampleAsync(letter.Key, i)).IsSuccess, letter.Key);
```

`catalog` is `ILetterCatalog` from the app's services.
