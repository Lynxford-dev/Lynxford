# Lynxford.Blazor components

How a form works is in the [guide](guide.md#a-form); here is everything around it. To see all of it alive:
`dotnet run --project samples/Lynxford.Blazor.Demo`.

## Set-up

```csharp
builder.Services.AddLynxfordBlazor(t => t.NotANumber = "Введіть число.");   // every built-in text can be replaced
```

```html
<link rel="stylesheet" href="_content/Lynxford.Blazor/lynx.css" />   <!-- first -->
<link rel="stylesheet" href="app.css" />                             <!-- the app after it -->
```

Restyle in two steps ([0026](decisions/0026-one-plain-stylesheet.md)): set variables, then override with one class.

```css
:root { --lynx-accent: #22523a; --lynx-radius: 0; }
.lynx-label { text-transform: uppercase; }
```

## Fields

| Component | Value | For |
|---|---|---|
| `LynxTextField` | `string` | text; `Lines="4"`; `type="password"`, `type="search" Live` |
| `LynxNumberField` | any number, nullable or not | `Format="N2"` |
| `LynxDateField` | `DateOnly`, `DateTime`, `TimeOnly` | the type decides between a date and a time |
| `LynxSelect` | any | one of a list; `Empty="Not assigned"` lets the user choose nothing |
| `LynxChoice` | any | one of a few, all in sight; `Cards` shows the hints |
| `LynxChips` | `IReadOnlyList<T>` | any of a few |
| `LynxFlags` | a `[Flags]` enum | the same, for an enum |
| `LynxCheckbox` | `bool` | a tick, or `Switch` |

- Common to all: `Label`, `Hint`, `Required` (only marks the label), `Class`. HTML attributes go to the input.
- Lists take `LynxOption<T>`: `new(OrderStatus.Ready, "Ready", "The customer can come")`.
- Without a form a field is just an input with a label. Inside a form it must belong to the operation, or say `PageOnly`.
- An app's own field:

```razor
@inherits LynxInput<string>
<LynxFieldFrame Field="this">
    <input type="color" @attributes="Control" @bind:get="Value" @bind:set="SetAsync" />
</LynxFieldFrame>
```

## Buttons and messages

- `LynxButton` is busy while its `OnClick` runs and ignores more clicks: no `saving` flag in the page. `Variant`: `Normal`,
  `Primary`, `Danger`, `Quiet` (an icon in a row).
- `LynxAlert Tone="LynxTone.Warning"` is a message that stays on the page.
- `LynxIcon Icon="…"` draws SVG paths; the strings are the app's own.
