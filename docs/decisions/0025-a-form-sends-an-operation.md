# 0025. A form sends an operation and shows its errors under the fields

Status: Accepted

## Context

An operation already carries its rules ([0015](0015-validator-checks-the-request-then-the-data.md)), and its failure already
names the broken fields. Pages threw that away: one line of text at the bottom of the dialog, a second set of checks written
for the inputs, a `saving` flag and a `try/finally` in every dialog. Three complaints came back again and again: "two fields
are not filled in" without saying which; a save button that stays grey until the only input loses focus; a dialog that says
"close me and open me again" after a conflict.

## Decision

```razor
<LynxForm Operation="() => command with { }" OnSaved="Close">
    <LynxTextField @bind-Value="command.Title" Label="Title" Required />
    <ReaderPicker Selected="command.ReaderIds" /> <LynxFieldError For="ReaderIds" Label="Readers" />
    <LynxFormErrors />
    <LynxSubmit>Save</LynxSubmit>
</LynxForm>
```

- **The user fills in the operation itself.** An operation behind a form is a record whose fields are properties with `set`
  and a sensible default; ids, the row version and whatever else the page supplies stay `init`. The fields bind straight to
  it, and nothing is copied from a form class into an input record into an operation. An operation no form fills
  (`DeleteNote(Guid NoteId)`) stays a positional record.
- **The form takes a function that returns the operation**, and the page returns a copy (`command with { }`): the user can
  type while the save is running, and what was checked must be what is saved.
- **A form class of the page's own only when the screen differs from the operation**: one dialog sends several operations, or
  a number is typed as text. A form class with the operation's own fields is a second copy to keep in step.
- **What does not apply is cleared by the operation**, not by the page: the tax group of a client who changed the tax system
  is still in the hidden field, and the handler drops it.
- **The operation's validator is the only set of rules.** `RequestValidator` runs it while the user types, without the data
  rules, which read the database; the pipeline runs both on the real send.
- **A field is matched by the end of its path**: `form.Title` on the page can be `Input.Title` in the operation. The longest
  match wins, and `For` settles the rest. An error nobody owns, or two fields own equally, is shown by `LynxFormErrors`:
  an error may land lower than it should, but it is never lost.
- **An error shows after its field was changed, or after a save was tried**, never on a form just opened.
- **The button is never disabled for an empty field.** A failed save scrolls to the first wrong field, focuses it, opens the
  section (tab, folded block) it is in, and lists every wrong field by name.
- **A conflict is a question.** `Reload` fetches the record, the typed text stays, and nothing is saved until the user picks
  a version.
- **Chrome 109 is the oldest browser supported** (the last one for Windows 7 and 8.1): no Popover API, and new CSS only with
  a fallback.
- `Lynxford.Blazor` depends on `Lynxford.Operations`, and through it on nothing an app with operations does not have.

## Rejected

- **An immutable operation and a form class mapped into it.** This was the first version of this record. In a real app nearly
  every dialog then had a class of its own, some equal to a DTO field by field, and mapping code that also held business
  rules. *Wins when* the screen really differs from the operation.
- **`EditForm` with `EditContext`.** It knows a field as an object and a property name, while a failure names a path, so every
  error would have to be translated back; and a dialog that sends one of several operations has no single model. *Wins when*
  the inputs are the framework's own `InputBase` ones.
- **`For="o => o.Input.Title"` on every field.** Checked by the compiler, but it repeats what `@bind-Value` says, and a dialog
  that builds two operations has no single `o`. *Wins when* names on the page and in operations rarely agree.
- **A disabled button until the form is valid.** It does not say what is missing, and it swallows the click of someone who has
  just typed the last field. *Wins when* the action is dangerous and the user has to type a phrase first.
- **Sending every key to the server** to keep the button up to date. On a slow link each key waits for a round trip.
- **An abstract base page.** A component can have one base class, and it fills with everything. The form is composed instead.

## Consequences

- `Operation` runs on every check, so it only builds; it must not throw on a half-filled form.
- A field that can be empty on the screen is nullable in the operation (`string? Name`, `decimal? Price`), although the
  validator guarantees a value by the time the handler runs: the handler writes `Name!`.
- `with { }` copies one level: a list inside the operation is shared with the copy.
- Two fields whose names end alike (`owner.Name`, and an error on `Client.Name`) can be confused when only one of them is on
  the page: name the property with `For`.
- A closed `LynxFormSection` stays in the page, hidden, so its fields cost a render: no heavy tables inside.
- Under every text field one line is always reserved for its error, so the button does not move away from a click in progress.

## Sources

- https://learn.microsoft.com/aspnet/core/blazor/forms/binding
- https://learn.microsoft.com/aspnet/core/blazor/components/class-libraries-with-static-assets
- https://www.w3.org/WAI/tutorials/forms/notifications/
