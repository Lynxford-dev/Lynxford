# 0055. What a component reads is a parameter, not an HTML attribute

Status: Accepted. Changes [0027](0027-fields-are-native-inputs.md), which had no parameter for `disabled`.

## Context

`disabled` and `readonly` were passed to the input as plain HTML. The browser needs nothing more, but a date field and a
`LynxPick` have a calendar and a list beside the input, so they looked the words up in the dictionary of attributes. A misspelt word
compiled and did nothing.

## Decision

- **A component never looks into `Attributes`.** What its own code depends on is a `[Parameter]`.
- **`Disabled`** is on every field, `LynxButton`, `LynxMenuItem`, `LynxMenu`, `LynxDropdown` and `LynxFilter`.
- **`Id`** is on `LynxMenu` and `LynxDropdown`: their panel finds its button by it.
- **`Dense`** (fields, buttons, `LynxTable`) and **`Fill`** (`LynxTable`, `LynxBoard`, `LynxScheduler`) were names of CSS classes to
  remember. `Class` is for the page's own classes only.
- **`ReadOnly`** is only on fields one types in (`LynxTextInput<T>`): HTML has no read-only list or tick.
- The rest (`placeholder`, `maxlength`, `type`, `title`, `aria-…`) stays HTML and goes to the element untouched.

## Rejected

- **A parameter for every HTML attribute.** Dozens of them that only pass a value on.

## Consequences

- `disabled` in small letters still works: Blazor matches the names of parameters whatever their case.
- `disabled="disabled"` is an error now; it is `Disabled` or `Disabled="@locked"`.
