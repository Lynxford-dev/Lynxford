# 0028. Dialogs, popups and toasts are drawn in one host

Status: Accepted

## Context

A menu inside a scrolling table is cut off by it; a dialog has to lie over the page, a list inside the dialog over the dialog,
a message over both. The browser has its own answer (`<dialog>`, the Popover API), but the oldest browser we support is
Chrome 109, and it has no Popover API.

## Decision

- **One `<LynxHost />` at the end of the layout** draws everything that lies over the page, as plain `position: fixed` blocks.
  The order is by `z-index` from one variable, `--lynx-layer`: dialogs, popups, toasts.
- **A popup is written where it belongs and drawn in the host.** It is redrawn together with the component that wrote it.
- **A dialog is awaited**: `ShowAsync` returns true when it did its work. The parameters are checked by the compiler.
- **The same dialog with the same parameters is opened once.** On a slow connection a second click arrives before the dialog
  is seen; it opens nothing and gets "the user gave up", so one Yes never does the work twice.
- **The keyboard is the browser's work** (`lynx-overlays.js`): the place of a popup, the arrows, Tab kept inside, the focus
  given back. Only "close" and "picked" travel to the server.
- **A click beside a dialog does not close it once something was typed.** Escape and ✕ do.
- **What closes fades away in the browser alone.** Blazor takes the block off the page at once; the script puts it back for
  the 0.18 s of the animation, deaf to clicks. The server knows nothing of it, and `--lynx-speed: 0s` switches it off.
- **The way out stands on the left**, what the dialog does on the right: nobody presses Save when they meant Cancel.
- **A dialog that throws is closed** by its own error boundary; the page and the connection live on. What breaks while a popup is
  drawn goes to the page that wrote it, to the error boundary there.

## Rejected

- **`<dialog>` and `showModal()`.** It keeps the focus and lies over everything by itself. But then popups and toasts must be
  in the same top layer, or they end up under it, and without the Popover API they cannot be. *Wins when* Chrome 114 is the
  oldest browser to support.
- **A popup drawn next to its button.** No host is needed. Any parent with `overflow` cuts it off. *Wins when* nothing on
  the page scrolls but the page.
- **`IsOpen` flags in the markup** instead of a service. The page then keeps a flag, the chosen record and a callback for
  every dialog. *Wins when* the dialog must be a part of the page's own state.
- **Closing in two steps in C#** ("closing", a pause, "closed"). Every dialog, popup and toast gets one more state and a timer
  on the server. *Wins when* the app itself has to act at the end of the animation.

## Consequences

- Without the host, the first dialog or popup throws and says what to add.
- A value cascaded by the page does not reach a popup's content or a dialog; a dialog gets parameters.
- An app that shows a layer of its own puts it above or below by `--lynx-layer` (1000).

## Sources

- https://developer.mozilla.org/docs/Web/API/Popover_API#browser_compatibility
- https://learn.microsoft.com/aspnet/core/blazor/fundamentals/handle-errors#error-boundaries
- https://www.w3.org/WAI/ARIA/apg/patterns/dialog-modal/
