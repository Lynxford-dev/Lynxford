# A notice is a row for each person, and a live page is told only to look again

The app before Lynxford kept one notice per company and kind: a broken key of one client pushed out that of another, and nobody could say who had
read what.

## Decision: the notice

- **A class for each kind**, like a letter: the compiler checks what is in it, and the settings page is made from the classes.
- **`[Display]` and `[NoticeRules]` are attributes, not members of `INotice`.** They describe the kind, and the settings show it before there is any notice to ask. The app does not
  start when a kind has no name. **Rejected: `static abstract` members**, checked by the compiler: a second interface and the class named twice, for one string.
- **Saved together with the data** (`SendWithSaveAsync`). The page is told after the commit. If the app stops between the two, the notice is there at the next load.
- **One row for each recipient.** The number on the bell is what is unread: a look at the list does not clear it, only an action does. *Rejected:* a separate "seen" mark. On a page that shows the list the number went away at once, and nobody noticed that something had come.
- **One matter, one unread notice** (`Key`). Ten messages in a chat are "×10", not ten rows. When the matter is settled, `WithdrawAsync` takes it away from everybody.
- **The older one is removed after the commit**, not inside the caller's save: two saves about one matter would delete the same row, and the user's data would be
  refused because of a notice. For a moment there may be two.
- **Who closes it for whom is said by the sender.** `oneForAll` closes it for the people of that call. Managers share one, the accountant who has to act gets one of
  their own, which a manager's click does not touch.
- **A shared notice is closed only by its button**, never by following its link or by "Mark all as read": that would take a job away from the others by accident.
- **A link is a path or an http(s) address.** It becomes an `href`, and `javascript:` there runs in the reader's browser.

## Decision: who gets it

- **The app names the people**, the package knows neither roles nor companies.
- **Each user switches kinds off**, on the site and by email apart, and all letters at once. Only a decision is stored, so a new default reaches those who never made one.
- **What concerns the safety of an account cannot be switched off** (`Always`).
- **Letters go through a class of the app** (`INoticeMailer`): only the app knows the addresses. So the package depends on neither Lynxford.Email nor Hangfire.

## Decision: the list is a component, not a page

- **`LynxNoticeList` has no address of its own.** The bell shows what is unread in its panel, "Clear" reads it all, and "All notifications" opens the whole list in a dialog. Nothing is deleted by a click; the app puts the same component on a page, in a tab or on a dashboard, or nowhere else.
- **The bell's `Footer`** takes the place of that button, for an app that has a page of its own.
- **Rejected: a ready page `/notifications` in the package.** It would bring its own route, layout and permission into somebody else's site. *Wins when* there is a
  ready-made site template with pages of its own.

## Decision: live pages

- **`LiveSignals`, inside the process.** A Blazor Server tab already has an open connection, so the server can redraw it without a hub.
- **A signal says "changed" and nothing else.** The page reads again with its own permissions, and a lost signal loses no data.
- **The topic is a record of the app's**: a misspelt string would be silence, a misspelt type does not compile.
- **A listener runs in its own `ExecutionContext`.** That of the publisher holds somebody else's request, language and transaction.

## Rejected

- **A SignalR hub.** A second connection beside the one there is. *Wins when* the client is not Blazor Server: WebAssembly, a phone app.
- **A backplane** (Redis) now. *Wins when* there are two servers; it goes into `LiveSignals`, and no page changes.
- **Ready libraries.** Novu and Notifo are services of their own; ABP and Orchard Core bring their whole framework. *Wins when* there are many channels (SMS, Slack) or
  people who are not developers write the notices.
- **The key as a unique index.** The second of two saves at one moment would fail, with the user's data in it.
- **A `Read` flag on the notice.** Then one person's click is everybody's. *Wins when* all notices are shared.

## Worth knowing

- The settings and the rows remember the class name: renaming a notice brings back its defaults.
- Someone in both lists of one matter keeps only the later notice.
- A notice older than 90 days is deleted, read or not (`KeepFor`).
- Not built yet: push to a phone or a closed browser, quiet hours, one letter a day instead of many.

Sources: [updating a component from outside](https://learn.microsoft.com/aspnet/core/blazor/components/synchronization-context),
[Noticed](https://github.com/excid3/noticed) (seen and read apart).
