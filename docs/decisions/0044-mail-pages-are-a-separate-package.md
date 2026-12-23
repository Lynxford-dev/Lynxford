# 0044. The mail pages are a separate package, and a letter lives in an iframe

Status: Accepted

## Context

The gallery and the journal are the same in every app. Hangfire brings its own page; ours can use Lynxford.Blazor. The preview has
to be exact: one style of the app leaking into the letter, and the admin sees something the customer does not.

## Decision

- **Lynxford.Email.Blazor**, two components, `LynxLetterGallery` and `LynxEmailJournal`. The app puts them on pages of its own, in its own
  layout. A console app or an API takes Lynxford.Email without a line of UI.
- **A letter is drawn in `<iframe sandbox="" srcdoc="…">`**: a document of its own. The app's styles, fonts and variables do not
  reach it. The empty `sandbox` forbids scripts, forms and navigation, so a click on a real reset link in the journal does not use it up.
- **It is the HTML that is sent**, except that pictures are written in place and links are pointed at a new window, which
  the sandbox does not open.
- **Everything goes through operations** with three permissions: `EmailPermissions.Samples` for the gallery, `Read` for the journal and
  `Send`. The gallery has only made-up data, so a designer or a translator may see it without seeing anybody's letters. Without
  `AuthorizationBehavior` nobody would ask for them, so the app does not start.

## Rejected

- **Shadow DOM.** Stops selectors, but inherited styles (font, colour, line height) and CSS variables go through.
- **`MarkupString` in a `div` with a reset.** Approximate by design, and a script in a letter would run as the admin.
- **A page at a fixed address, as Hangfire's.** It would have its own layout and its own sign-in rules. *Wins when* an app without
  Blazor wants the journal.

## Consequences

- The handlers are public: the mediator generated in the app has to see them.
- The frame has the height the page gives it and scrolls inside: with an empty sandbox nobody can measure the letter.
