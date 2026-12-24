# A form sends an operation and shows its errors under the fields

Pages had one line of text at the bottom, a second set of checks for the inputs, a `saving` flag and a `try` in every dialog.

## Decision: the form

- **The user fills in the operation itself**: a record with `set` on what is typed and `init` on ids and the row version. A form class of the page's own only
  when the screen differs from the operation.
- **The form takes a function that returns the operation**, a copy (`command with { }`): the user may type while it is being saved.
- **The operation's [validator](validation.md) is the only set of rules**, run while the user types, without the data rules.
- **A field knows its exact path**: from `@bind-Value`, or told by a lambda in `For`. An error whose field is not on the page is shown by
  `LynxFormErrors`, never lost.
- **An error shows after the field was changed or a save was tried.** A failed save goes to the first wrong field and opens the section it is in.
- **The button is never disabled for an empty field.** A grey button does not say what is missing.
- **A conflict is a question in a dialog**: take their version, or save mine. What was typed stays either way.

## Decision: the fields

- **The browser's own inputs** in one common frame: label, input, one line for the hint or the error. They open at once on a slow connection, and the keyboard, the
  phone and the screen reader already work.
- **What a component's code reads is a `[Parameter]`** (`Disabled`, `ReadOnly`, `Id`, `Dense`, `OnClick`…); it never looks into `Attributes`. A
  misspelt word there compiled and did nothing.
- **Every other HTML attribute reaches the element untouched**, on every component. We do not look for misspelt parameters; other libraries do not either.
- **`ReadOnly` only where one types**: HTML has no read-only list or tick, there it is `Disabled`.
- **A field never changes what was typed.** What is not a number stays on the screen with an error, and the page keeps the last good value.
- **A cleared text is `null`**, or `""` where the property cannot be null.
- **A date is typed as text and picked from our own calendar.** The browser's date input fills the year from the right, cannot be pasted into and speaks
  its own language. The separators put themselves in the browser; the server reads whatever was typed. `Min`, `Max` and `Off` close days.
- **Waiting for the typing to stop is done in the browser** (`Live`), so the letters in between are never sent.
- **Chrome 109 is the oldest browser**, the last one for Windows 7.

## Rejected

- **`EditForm`.** It knows a field as an object and a name, a failure names a path. *Wins when* the inputs are the framework's own.
- **An immutable operation and a form class mapped into it.** The first version: nearly every dialog had a second copy.
- **Finding a field by the end of its path.** It guesses. **`For` on every field** repeats the binding.
- **`LynxForm<TOperation>`.** A dialog that sends one of several operations has no single type.
- **A button disabled until the form is valid.** *Wins when* the action is dangerous and a phrase must be typed.
- **Sending each key to the server.** **A base page**: a component has one base class, and it fills with everything.
- **Our own drop-down for every list.** *Wins when* options need markup or a search: `LynxPick`.
- **`<input type="number">`.** An empty string for "12,5x", and the mouse wheel changes it. *Wins when* it is a plain counter.
- **`<input type="date">`.** *Wins when* the field is used mostly on phones. **A strict mask**: *wins when* the text has one form, like a card number.
  **A calendar library**: *wins when* ranges and several months are needed.
- **A parameter for each HTML attribute.** Dozens that only pass a value on.

## Worth knowing

- A field that may be empty on the screen is nullable in the operation, although the validator guarantees a value for the handler.
- `with { }` copies one level: a list inside is shared with the copy.
- `Operation` runs on each check, so it only builds.
- `disabled` in small letters works, `disabled="disabled"` does not compile: it is a parameter.
- "1,234.56" is refused, not guessed. A two-digit year is read as .NET does.
- `Off` only helps in the page; a rule that matters is in the validator too.

Sources: [form notifications](https://www.w3.org/WAI/tutorials/forms/notifications/),
[JavaScript initializers](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/startup#javascript-initializers),
[date picker pattern](https://www.w3.org/WAI/ARIA/apg/patterns/dialog-modal/examples/datepicker-dialog/).
