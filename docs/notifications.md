# Lynxford.Notifications

Notices inside the app: a bell, a list, each user's own settings, and letters for those who want them. The reasons are in
[notifications](decisions/notifications.md); a working app is `samples/Lynxford.Notifications.Demo` (`dotnet run`, no Docker needed).

## Set-up

```csharp
builder.Services.AddMediator((MediatorOptions o) =>
{
    o.Assemblies = [typeof(CreateClientRequest), typeof(LynxNoticeBell)];   // the bell's operations are in the package
    …
});
builder.Services.AddLynxfordNotifications<AppDbContext>(typeof(Program).Assembly);   // where the notices are
builder.Services.AddLynxfordNotificationsBlazor();
builder.Services.AddScoped<INoticeMailer, NoticeMailer>();   // yours, below; only if a notice is also sent as a letter
```

- The context: `UseLynxford<Guid>(sp)` or `UseDomainEvents(sp)`, and `modelBuilder.ApplyLynxfordNotifications();` before `ApplyLynxfordConventions`,
  then a migration. It adds three tables in the schema `notifications`. `encrypted: true` encrypts titles and texts like your own columns.
- The permission checker says yes to `NoticePermissions.Own` for everybody who is signed in. `ICurrentUserId<Guid>` says who that is, in an
  operation and in the tab.
- The page: `_content/Lynxford.Notifications.Blazor/lynx-notifications.css` after `lynx.css`.

What is missing (the tables, domain events, the mailer) stops the app at its start.

## A notice

```csharp
[Display(Name = "A client's key stopped working", GroupName = "Clients")]
[NoticeRules(Email = NoticeEmail.On)]
public sealed record KeyBroken(Guid ClientId, string Client) : INotice
{
    public string Title => $"{Client}: the key does not work";
    public string Link => $"/clients/{ClientId}";
    public string Key => $"key:{ClientId}";
}
```

| Member | |
|---|---|
| `Title`, `Text`, `Link` | What the user sees. A link is a path in the app or an http(s) address; anything else is an exception |
| `Key` | The matter. A new notice replaces the unread one with the same key and shows "×2" |
| `Scope` | The company, when a user has several |
| `[Display]` | The kind in the user's settings. Without a `Name` the app does not start |
| `[NoticeRules]` | `Always`: cannot be switched off. `Email`: `Never` (default), `Off`, `On`, `Always` |

## Sending

```csharp
await notices.SendWithSaveAsync(db, new KeyBroken(client.Id, client.Name), managers, oneForAll: true, ct);
await notices.SendWithSaveAsync(db, new KeyBroken(client.Id, client.Name), [accountant], ct: ct);
await db.SaveAsync(ct);                              // the data and the notices, or neither

await notices.WithdrawAsync($"key:{client.Id}", ct); // after the save that fixed it: gone from every unread list
```

- `oneForAll`: the first to press "Got it" closes it for the others of that call. Without it everybody reads their own.
- Keep the two lists apart: somebody in both gets only the later notice.
- The app decides who gets it, and leaves out whoever did it. A user who switched the kind off is left out by the package.
- `SendAsync` saves by itself, for a job with nothing else to save.
- Somebody leaves the company: `RemoveAsync(userId, $"company:{id}")`.

## Letters

```csharp
internal sealed class NoticeMailer(ILetterSender letters) : INoticeMailer
{
    public async Task QueueAsync(DbContext db, INotice notice, IReadOnlyList<Guid> userIds, CancellationToken ct)
    {
        foreach (var to in await db.Set<User>().Where(u => userIds.Contains(u.Id)).Select(u => u.Email!).ToListAsync(ct))
            await letters.SendWithSaveAsync(db, to, new NoticeLetter(notice.Title, notice.Text, notice.Link), ct);
    }
}
```

`userIds` are only those who want a letter. A limit on how often one comes is the letter's `Cooldown`.

## On the page

```razor
<LynxNoticeBell Scope="@($"company:{companyId}")" />
<LynxNoticeList />
<LynxNoticeSettings Show="k => isManager || k.Kind != nameof(ClientHandedOver)" />
```

The number is what is unread. The bell shows only that: "Clear" reads it all, and "All notifications" opens the whole list, read or not. An app with a page of its own puts a link to it into `Footer` instead.

## Any other part of the page

A button with the number of unanswered chats, a board two people look at:

```csharp
public sealed record ChatsOf(Guid CompanyId);        // the topic: a record of yours

signals.Publish(new ChatsOf(companyId));             // LiveSignals, after the commit: in an AfterSave event handler
```

```razor
<LynxLive Topic="new ChatsOf(companyId)" OnChange="ReloadAsync" />
```

The signal carries no data; the page loads it itself. Signals that come together are one call. It works within one server: with several, a
page on another one shows the change at its next load.
