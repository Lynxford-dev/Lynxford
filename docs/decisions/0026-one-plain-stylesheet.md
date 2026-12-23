# 0026. Components are styled by one plain stylesheet, one class per rule

Status: Accepted

## Context

The components need a decent look of their own, and every app will change it. The two apps they were made for look nothing
alike. With MudBlazor every change was a fight: deep selectors, `!important`, a theme object in C#.

## Decision

- **One file, `lynx.css`**, linked by the app before its own: `<link href="_content/Lynxford.Blazor/lynx.css" />`.
- **Colours and sizes are variables** (`--lynx-accent`, `--lynx-border`, `--lynx-height`, …). A theme, dark included, is a few
  lines that set them.
- **Every rule is one class strong.** States are written inside `:where()`, which adds no weight:
  `.lynx-control:where([aria-invalid])`. So one class of the app, loaded later, always wins, and a reset that styles bare
  tags (`button { … }`) does not break a component.
- **State is an attribute the screen reader reads too**: `aria-invalid`, `aria-busy`, `aria-selected`. There is no second
  set of `--invalid` classes to keep in step.
- Only what Chrome 109 has: `:where` and `:has`, but no `color-mix`, no nesting, no popover.

## Rejected

- **CSS isolation (`.razor.css`).** It adds an attribute to each selector, so an app's single class loses, and it does not
  reach a child component without `::deep`. The first form used it. *Wins when* a component is not meant to be restyled.
- **`@layer`.** Everything outside a layer beats everything in it, so the app's bare-tag reset would undress the buttons.
  *Wins when* the app has no global tag styles, or keeps them in a layer below.
- **A theme object in C#.** A second language for what CSS variables do. *Wins when* a theme is edited by users at run time.
- **Tailwind or a design-system package.** A build step and a dependency for every app. *Wins when* the app has it anyway.

## Consequences

- The order of the two `<link>`s matters.
- A new component adds its rules to this file and uses the variables, not colours.
- Class names are public: renaming one breaks an app's look, so it goes into the release notes.

## Sources

- https://developer.mozilla.org/docs/Web/CSS/:where
- https://learn.microsoft.com/aspnet/core/blazor/components/css-isolation
