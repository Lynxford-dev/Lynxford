# A letter is a .razor with samples, saved first and then sent

Letters were HTML strings with `{{Name}}` in them: a misspelt one went out to a customer, and "did they get it?" had no answer.

## Decision: the letter

- **One component**, `RepairReadyEmail.razor` with `@implements ILetter<…>`; its properties are the data, the compiler checks every name.
- **The object the app made is what is drawn**, by its markup alone. `@inject` and lifecycle methods would not work, so they stop the app at its start. A letter
  that needs a service is a record and a `LetterView` of it.
- **Samples are part of the letter**, or it does not compile. The gallery and a test draw them.
- **A letter without a name in `[Display]` stops the app at its start**: the journal would show the name of a class.
- **Building blocks hold the tables and inline styles** that Outlook and Gmail need. The plain text is made from the same view. Pictures travel inside.

## Decision: the sending

- **A letter is a row**, saved together with the data (`SendWithSaveAsync`) or alone. The journal is that table, not a log beside the queue.
- **It is drawn when it is queued**: a mistake reaches the caller, and the journal shows what really went out.
- **Our own retries**, because the journal has to know the next one. Each attempt is a row, written before the letter goes. A letter past its `ValidFor` is not sent.
- **At most two copies.** After two attempts nobody knows the end of, the letter is given up. "Exactly once" is impossible: the answer of the service can be lost.
  An app that stops lets a letter go to its end.
- **One `UPDATE` takes a letter**, so two servers never send the same one. A job every minute finds the forgotten.
- **Subject and body are encrypted** (Data Protection): they hold codes and links. A letter with `KeepContent => false`, the default with `ValidFor`, is erased once it is
  sent. Logs have neither the address nor the reason.
- **Kept for 90 days** by default.
- **Outside of production the app does not start** until it says where letters go (`RedirectAllTo`) or that real people may get them. A letter that was already
  waiting is redirected too.
- **The mail service is an interface the app implements** (`IEmailTransport`), about thirty lines:

| The transport | Means | What follows |
|---|---|---|
| returns the service's id | taken | `Sent` |
| returns a `Failure` | refused for good | `Failed`, no retries |
| throws | not this time | the next attempt |

## Decision: jobs and pages

- **Background jobs are plain Hangfire**, also for the app's own. In a job goes what must survive a restart, not what the user waits for. Its arguments are ids, never
  secrets; it can run twice; it is enqueued after the save; what must not be lost has a status in a table of its own.
- **The gallery and the journal are a package of their own**, Lynxford.Email.Blazor. A letter is shown in an `<iframe sandbox="">`: the app's styles do not reach it, and a click on
  a real reset link does not use it up.
- **Three permissions**: `Samples` for the gallery (made-up data), `Read` and `Send` for the journal.

## Rejected

- **Text templates** (Scriban, Handlebars). *Wins when* people who do not build the app edit the letters. **MJML, react-email**: *wins when* marketing letters appear.
- **Random sample data.** A gallery that changes cannot be compared.
- **Hangfire's history, or only the provider's log, as the journal.** The one is deleted in a day, the other never sees what did not reach it.
- **A package for each mail service, or SMTP inside.** *Wins when* a third app copies the same class.
- **`BackgroundService` with a channel.** *Wins when* losing the work is fine. **Quartz**: *wins when* timetables get complicated.
- **Lynxford.Jobs.** It would rename `Enqueue`. *Wins when* the same lines around jobs are written a third time.
- **Shadow DOM or `MarkupString` for the preview.** Styles go through, and a script in a letter would run as the admin.
- **A page of our own at a fixed address, as Hangfire's.** *Wins when* an app without Blazor wants the journal.

## Worth knowing

- Changing a text means a release. How it looks in a real Outlook is checked there.
- The Data Protection keys are kept, and not in the same database: its copy would open the letters. Without them the journal has no texts.
- `Delivered` and `Bounced` come only when the app passes on the service's reports, in any order: a letter that bounced stays so.
- A cooldown counts the letter's type and its `Purpose`: a code to sign in does not hold back a code to change the password.
- The cooldown is kept by one server: two of them, or `SendWithSaveAsync`, may let a second letter through.
- The names of the recurring jobs hold the app's name, so two apps can share one Hangfire storage.
