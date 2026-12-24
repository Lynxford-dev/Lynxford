# A page loads in parts, what lies over it is in one host, and an error stops at the edge

In Blazor Server an exception nobody caught ends the connection: the whole tab with everything typed in it.

## Decision: loading and errors

- **`LynxLoad` takes the operation itself.** It is a record, so "ask for something else" is "not equal to the last one"; no reload call when a filter changes.
- **The old content stays, dimmed, until the new comes.** An answer to an earlier question is dropped and its work cancelled.
- **A failure takes the place of the content**, with a button to try again: old data may be another record's.
- **`LynxActions.RunAsync`** is for an operation without a form.
- **An exception from an operation becomes a failure** with a plain text, logged with the operation's name. One in the page's code after a click is caught
  by the component that called it: a message, nothing lost. Under that lies `LynxErrorBoundary` for drawing and plain buttons.

## Decision: dialogs, popups, toasts

- **One `<LynxHost />` at the end of the layout** draws everything over the page. Without it the first dialog throws; so does a second host.
- **A popup is written where it belongs and drawn in the host**, so no scrolling parent cuts it off.
- **A dialog is awaited** and answers. The same one with the same parameters opens once: on a slow connection a second click comes before it is seen.
- **The keyboard is the browser's work**: arrows, Tab kept inside, focus given back.
- **A click beside a dialog does not close it once something was typed.** Escape and ✕ do.
- **The way out stands on the left**, what the dialog does on the right.
- **A dialog that throws is closed**; the page lives on. What breaks in a popup goes to the page that wrote it.
- **What closes fades in the browser alone**; the server knows nothing of it. A toast waits while the pointer or the focus is on it.

## Rejected

- **An `ErrorBoundary` around each part.** It throws the part away with what was typed. *Wins when* the drawing itself can break, as in a dialog.
- **Streaming rendering.** *Wins when* the page is static.
- **`<dialog>` and the Popover API.** Chrome 109 has no popover, and a popup would lie under the dialog. *Wins when* Chrome 114 is the oldest.
- **A popup drawn next to its button.** *Wins when* nothing scrolls but the page.
- **`IsOpen` flags in the markup.** A flag, a record and a callback for each dialog. *Wins when* the dialog is a part of the page's own state.
- **Closing in two steps in C#.** *Wins when* the app must act at the end of the animation.

## Worth knowing

- A value cascaded by the page does not reach a popup or a dialog; the form, its section and the dialog around a popup do.
- An operation with a list inside is compared by the list's reference: a new list on each render loads on each render.
- A closed tab of `LynxTabs` does not exist outside a form, so it loads when opened.
- `--lynx-layer` (1000) puts the app's own layers above or below.

Sources: [error handling](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/handle-errors),
[Popover API](https://developer.mozilla.org/docs/Web/API/Popover_API#browser_compatibility),
[modal dialogs](https://www.w3.org/WAI/ARIA/apg/patterns/dialog-modal/).
