# 0032. A theme is a record of colours

Status: Accepted

## Context

An app wants a light and a dark theme, and some want their users to choose colours of their own. In CSS alone ([0026](0026-one-plain-stylesheet.md))
that means a class for every theme, and nowhere to put a colour that comes from the database.

## Decision

- **`LynxTheme` is a record**: `LynxTheme.Light`, `LynxTheme.Dark`, `LynxTheme.Light with { Accent = "#22523a", Radius = 0 }`. It is compared
  by value and kept as JSON.
- **`<LynxThemeProvider Theme="theme" />`** in the layout writes it as the same variables `lynx.css` uses. The rules do not
  know where a colour came from.
- **A colour is `#rgb` or `#rrggbb`, checked when it is set.** The text goes into a `<style>`; without the check a user's theme
  could bring any CSS to everyone who sees it.
- **The text on the accent is worked out**: black or white, whichever has more contrast.
- **Another theme spreads as a circle from the click** (View Transitions). Where the browser has none, Chrome 109 included,
  the colours pass smoothly into each other. A user who asked the system for less motion gets neither.

## Rejected

- **A theme object with sizes, shadows and fonts too.** Those are the app's stylesheet. *Wins when* users edit them as well.
- **A class for every theme in the app's CSS.** *Wins when* there are two fixed themes and no choice of colours; it still works,
  without the provider.
- **All the shades from one accent colour.** Few accents give a good set without a designer. *Wins when* users find the many
  colours too much.

## Consequences

- An app with one theme needs neither the record nor the provider.
- The provider's variables win over the ones in the app's `:root`.
- Where the choice is kept (the user's settings, a cookie) is the app's business.
- `Paper`, the colour of the page, is painted by the app: `background: var(--lynx-paper)`.

## Sources

- https://developer.mozilla.org/docs/Web/API/View_Transition_API
- https://developer.mozilla.org/docs/Web/CSS/@property
- https://www.w3.org/TR/WCAG22/#contrast-minimum
