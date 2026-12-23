# 0027. A field is the browser's own input in one common frame

Status: Accepted. `disabled` got a parameter in [0055](0055-disabled-is-a-parameter.md).

## Context

Real pages had five kinds of text box, three kinds of drop-down and bare `<input>`s beside them, each with its own label,
error line and copy of the value. In Blazor Server a field has one more trap: whatever it does on a key press or a click
travels to the server and back.

## Decision

- **Native inputs.** `LynxSelect` is a `<select>`, a time an `<input type="time">`, `LynxChoice` radio buttons,
  `LynxChips` checkboxes. A date is the exception ([0031](0031-a-date-is-typed-as-text.md)). They open at once on any connection; the keyboard, the phone and the screen reader already work.
- **One frame, `LynxFieldFrame`**: label, input, one line for the hint or the error. Every field uses it, the app's own too.
- **HTML stays HTML.** `placeholder`, `maxlength`, `disabled`, `type="password"`, `list` are passed to the input untouched and
  have no C# parameter.
- **A field works without a form**: in a toolbar, in a table row (`Class="lynx-dense"`). `PageOnly` marks one that stands
  inside a form but is not a part of the operation.
- **A field never changes what was typed.** Text that is not a number stays on the screen with an error, blocks the save, and
  the page keeps the last good value. A number out of range is the validator's business, not clamped by the field.
- **Waiting for the typing to stop is done in the browser** (`Live`), so the letters in between are never sent. A time is
  reported only when it is whole.

## Rejected

- **A drawn drop-down for every list.** It looks the same everywhere, but needs a trip to the server to open, a popup, and its
  own keyboard code. *Wins when* options need markup or a search: that is `LynxPick`.
- **`<input type="number">`.** It gives an empty string for "12,5x", changes the number on a mouse wheel, and takes a comma
  or a dot depending on the browser's language. *Wins when* the field is a plain counter.
- **Waiting on the server** (each key is sent, the server waits for a pause). The page looks the same, but all the letters
  still travel. *Wins when* there is no script on the page.
- **The framework's `InputBase`.** It requires an `EditContext`, which [0025](0025-a-form-sends-an-operation.md) rejected.

## Consequences

- An open native list looks as the operating system draws it.
- "1,234.56" is refused, not guessed; a space between thousands is fine.
- When the page does not accept a value, Blazor sees no difference and would leave the wrong one on the screen: `LynxInput`
  has `SetOrRedrawAsync` for that. A field that binds with `@bind` does not need it.
- `lynx.css` and the script that Blazor loads by itself (`Lynxford.Blazor.lib.module.js`) are both needed.

## Sources

- https://learn.microsoft.com/aspnet/core/blazor/fundamentals/startup#javascript-initializers
- https://learn.microsoft.com/aspnet/core/blazor/components/event-handling#custom-event-arguments
