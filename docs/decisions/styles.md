# One plain stylesheet, one class per rule; a theme is a record of colours

Two apps that look nothing alike use the components. With MudBlazor each change was a fight with deep selectors and `!important`.

## Decision

- **One file, `lynx.css`**, linked before the app's own. Colours and sizes are variables (`--lynx-accent`).
- **Every rule is one class strong**: states are inside `:where()`, which adds no weight. So one class of the app, loaded later, always wins, and a reset of
  bare tags does not break a component. A test checks it.
- **State is an attribute the screen reader reads too** (`aria-invalid`, `aria-busy`), not a second set of classes.
- **`LynxTheme` is a record**: `LynxTheme.Light with { Accent = "#22523a" }`, compared by value, kept as JSON. `LynxThemeProvider` writes it as the same variables.
- **A colour is checked when it is set** (`#rgb`, `#rrggbb`): it goes into a `<style>`, and a user's theme could bring any CSS to others.
- **The text on the accent is worked out**, black or white, by contrast.
- Another theme spreads from the click where the browser can; nobody who asked for less motion sees it.

## Rejected

- **CSS isolation.** An app's single class loses. *Wins when* a component is not meant to be restyled.
- **`@layer`.** The app's bare-tag reset would undress the buttons. **Tailwind**: *wins when* the app has it anyway.
- **Sizes, shadows and fonts in the theme.** They are the app's stylesheet. *Wins when* users edit them.
- **A class for each theme.** *Wins when* there are two and no choice of colours; it still works.
- **All shades from one accent.** Few accents give a good set.

## Worth knowing

- Class names are public: renaming one goes into the release notes.
- The provider's variables win over the app's `:root`. An app with one theme needs no provider.
- The app paints the page (`background: var(--lynx-paper)`) and keeps the user's choice.

Sources: [:where](https://developer.mozilla.org/docs/Web/CSS/:where), [contrast](https://www.w3.org/TR/WCAG22/#contrast-minimum).
