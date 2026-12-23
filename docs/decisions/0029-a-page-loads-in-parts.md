# 0029. A page loads in parts, and an exception stops at the page's edge

Status: Accepted

## Context

Every page had the same lines: a `loading` flag, a `try`, a spinner, an error text, a reload after each change, and a race
when the user picked another record before the first one came. And in Blazor Server an exception nobody caught ends the
connection: the whole tab is lost with everything typed in it.

## Decision

- **`LynxLoad` takes the operation itself**: `Operation="new GetOrder(id)"`. An operation is a record, so "ask for something
  else" is "it is not equal to the last one". No reload call when a filter or a page changes.
- **The old content stays, dimmed, until the new comes.** The spinner appears after 0.3 s, so a quick answer does not blink.
- **The first time a `LynxLoader` stands there**: a ring, or one of the app's own pictures (`AddLynxLoaders`). They are image files,
  because an animated SVG holds its movement itself and needs no component.
- **An answer to an earlier question is dropped**, and its work is cancelled.
- **A failure takes the place of the content**, with a button to try again. Old data is not left there: it may be another
  record's.
- **`LynxActions.RunAsync` is for an operation without a form**: a message on failure, one text for every conflict. The page
  reloads whatever the answer was.
- **An exception from an operation becomes a failure** with a plain text, in `LynxForm`, `LynxLoad` and `LynxActions` alike. It is
  logged as an error with the operation's name. [0001](0001-expected-failures-are-results.md) stands: code below the page
  still does not catch what it cannot handle.
- **An exception in the page's own code after a click, a drop or a save** is caught by the component that called it: logged, a
  message, nothing lost. Under that lies `LynxErrorBoundary` in the layout for what no component calls: drawing, a plain button.

## Rejected

- **An `ErrorBoundary` around each part.** It catches what drawing throws, not only the operation, but it also throws the part
  away: a form would lose what was typed. *Wins when* the drawing itself can break; `LynxDialogs` puts one around a dialog.
- **Streaming rendering.** It is for pages without a connection. *Wins when* the page is static.
- **A component of the app's as the loader.** *Wins when* a picture and a text are not enough; until then `Waiting` takes any markup.
- **A cache of answers.** *Wins when* the same question is slow and asked often: [0051](0051-a-read-says-it-is-cached.md), below the page.

## Consequences

- An operation with a list inside is compared by the list's reference: a new list on every render loads on every render.
- With prerendering a part loads twice, as any `OnInitializedAsync` does.
- A closed tab of `LynxTabs` does not exist outside a form, so what is in it loads when it is opened.

## Sources

- https://learn.microsoft.com/aspnet/core/blazor/fundamentals/handle-errors#global-exception-handling
