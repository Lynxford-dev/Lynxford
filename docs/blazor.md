# Lynxford.Blazor components

How a form works is in the [guide](guide.md#a-form); here is everything around it. To see all of it alive:
`dotnet run --project samples/Lynxford.Blazor.Demo`.

## Set-up

Blazor Server on .NET 10, components drawn interactively (`InteractiveServer`): on a static page nothing reacts to a click. Forms, tables
and `LynxLoad` send operations, so the app has [the pipeline](guide.md#the-pipeline). Browsers from Chrome 109 on.

```csharp
builder.Services.AddLynxfordBlazor(t => t.NotANumber = "Введіть число.");   // every built-in text can be replaced
```

A whole language goes into [a file of texts](guide.md#texts-in-the-users-language) instead.

Dates and numbers follow the thread's culture. An app that keeps its threads on the invariant one names the language there too:
`t.Culture = CultureInfo.GetCultureInfo("uk-UA")`. "Today" is the server's day; when the users are elsewhere, `t.TimeZone` says where.

```html
<link rel="stylesheet" href="_content/Lynxford.Blazor/lynx.css" />   <!-- first -->
<link rel="stylesheet" href="app.css" />                             <!-- the app after it -->
```

In the layout, in its interactive part, one net under every page and one host for what lies over it:

```razor
<LynxErrorBoundary>@Body</LynxErrorBoundary>
<LynxHost />
```

What breaks after a click on a Lynxford component is logged and told in a message, and the page stays as it was. The net is for
the rest: a page that breaks while it is drawn, a plain `<button @onclick>`. It takes the page away, typed text included.

Restyle in two steps ([styles](decisions/styles.md)): set variables, then override with one class.

```css
:root { --lynx-accent: #22523a; --lynx-radius: 0; --lynx-speed: 0s; }   /* the last one: no movement at all */
.lynx-label { text-transform: uppercase; }
```

Themes to choose from, the user's own included ([styles](decisions/styles.md)): once in the layout,

```razor
<LynxThemeProvider Theme="@(dark ? LynxTheme.Dark : LynxTheme.Light with { Accent = settings.Accent })" />
```

It writes a `<style>`; under a strict Content-Security-Policy give it the request's `Nonce`.

A user's colour is checked with `LynxTheme.IsColor` in the validator of the operation that saves it.

## Fields

| Component | Value | For |
|---|---|---|
| `LynxTextField` | `string` | text; `Lines="4"`; `type="password"`, `type="search" Live` |
| `LynxNumberField` | any number, nullable or not | `Format="N2"`; `Live` for a total that follows the digits |
| `LynxDateField` | `DateOnly`, `DateTime`, `TimeOnly` | typed (`26022026`) or picked; `Min`, `Max`, `Off="LynxCalendar.Weekend"` ([forms](decisions/forms.md)) |
| `LynxCalendar` | `DateOnly?` | the same calendar, open on the page |
| `LynxSelect` | any | one of a list; `Empty="Not assigned"` lets the user choose nothing (a nullable value); `Text` is shown for a value no longer on the list |
| `LynxPick` | any | one of many, found by typing: all the `Options`, or `Search` on the server; `Other` accepts a text off the list |
| `LynxChoice` | any | one of a few, all in sight; `Cards` shows the hints |
| `LynxChips` | `IReadOnlyList<T>` | any of a few |
| `LynxFlags` | a `[Flags]` enum | the same, for an enum |
| `LynxCheckbox` | `bool` | a tick, or `Switch` |
| `LynxFiles` | hands files to `OnFiles` | drop or choose; `Accept`, `MaxMegabytes` (10), `MaxCount` (1). They look at the name and the size only: the server checks what is inside |

- Common to all: `Label`, `Hint`, `Required` (only marks the label), `Disabled`, `Class`; `ReadOnly` where one types. HTML attributes go to the input.
- A cleared text is `null` where the property is `string?`, and `""` where it is `string`.
- Lists take `LynxOption<T>`: `new(OrderStatus.Ready, "Ready", "The customer can come")`.
- Without a form a field is just an input with a label. Inside a form it must belong to the operation, or say `PageOnly`.
- Numbers: `1,5` and `1.5` are the same. `1,234` is refused where the language puts a comma between thousands: it could mean either.
- An app's own field (`LynxTextInput<T>` when one types in it: it has `ReadOnly`):

```razor
@inherits LynxInput<string>
<LynxFieldFrame Field="this">
    <input type="color" @attributes="Control" @bind:get="Value" @bind:set="SetAsync" />
</LynxFieldFrame>
```

## Buttons and messages

- `LynxButton` is busy while its `OnClick` runs and ignores more clicks: no `saving` flag in the page. `Variant`: `Normal`,
  `Primary`, `Danger`, `Quiet` (an icon in a row).
- `LynxAvatar Name="Iris Novak" Image="@url"` is a person or a company: the photo, or the initials when there is no address.
- Where a text is not enough, write markup: `OptionContent` in `LynxChips`, `LynxFlags`, `LynxChoice` and `LynxPick`, `Start` before
  the title of a `LynxDialog`, the inside of a `LynxTimelineItem`. `LynxSelect` is the browser's own list and takes only text.
- `LynxTimeline` with a `LynxTimelineItem Title="Sent" Time="…"` for each event is a history on a line. `Tone` colours the dot,
  `Ahead` leaves it empty, and anything written inside stands under the time.
- `LynxAlert Tone="LynxTone.Warning"` is a message that stays on the page.
- `LynxIcon Icon="…"` draws SVG paths; the strings are the app's own.

## Dialogs, menus, messages

One `<LynxHost />`, and only one (a second throws), at the end of the layout, in its interactive part, draws all of them ([pages](decisions/pages.md)).

```razor
@inject LynxDialogs Dialogs
@inject LynxToasts Toasts

if (await Dialogs.ConfirmAsync("Delete the order?", "It cannot be brought back.", "Delete", danger: true)) …
if (await Dialogs.ShowAsync<OrderDialog>(new() { { d => d.OrderId, id } })) await ReloadAsync();   // true: it did its work
var newId = await Dialogs.ShowAsync<OrderDialog, int>();                                          // or it answers with a value
Toasts.Success("The order is saved.");
```

A dialog is a component whose markup is a `LynxDialog`. A form goes around it, so that the buttons are inside the form:

```razor
<LynxForm Operation="() => command" OnSaved="_ => Dialog.Done()">
    <LynxDialog Title="Order" Width="40rem">
        <ChildContent>…fields…</ChildContent>
        <Actions>
            <LynxFormErrors />
            <LynxButton OnClick="Dialog.Cancel">Cancel</LynxButton>
            <LynxSubmit>Save</LynxSubmit>
        </Actions>
    </LynxDialog>
</LynxForm>

@code { [CascadingParameter] private LynxDialogHandle Dialog { get; set; } = default!; }
```

- Five toasts are shown at a time, the rest wait their turn, the first come first: `<LynxHost MaxToasts="3" />`. Good news stays
  5 seconds, bad news 10.
- `Start` stands before the title (an icon, a photo), `End` in the title bar before the ✕ (the buttons of a file viewer).
- In `Actions` the way out comes first: a first button that is not `Primary` or `Danger` stands on the left, the rest on the right.
- A dialog that saves and stays open sets `Dialog.Saved = true`: the opener gets true however it is closed later.
- It does not close while its form is saving. Going to another page closes it. One that throws is closed, logged, and says so.
- `LynxMenu` with `LynxMenuItem`s (`Danger`, `Href`, `Disabled`, `<hr />` between them); without a `Trigger` it is three dots.
- `LynxFilter` ticks the values to filter a list by; `LynxDropdown` is a button with a panel that holds anything.
- `LynxPopup` is what they are built on, for the app's own. Of the values cascaded around it only the form, its section and the dialog reach its content.

## Loading and actions

Why so: [pages](decisions/pages.md).

```razor
<LynxLoad @ref="order" Operation="new GetOrder(Id)" Context="o" OnLoaded="o => command = SaveOrder.From(o)">
    <h2>@o.Customer</h2>
</LynxLoad>
```

- It loads again when the operation changes: another `Id`, another page, another filter. After a change call `ReloadAsync()`.
- The first time a `LynxLoader` stands there. The app's own animated pictures, one at random each time:
  `builder.Services.AddLynxLoaders("img/wave.svg", "img/flip.svg")`. Another text: `<Waiting><LynxLoader Text="Opening the client…" /></Waiting>`.
- `<LynxLoaderGallery />` shows all of them side by side, for a page of the app's admin.
- Something the user types into must stand outside of it, or it is drawn anew with every answer.

```csharp
await Actions.RunAsync(new DeleteOrder(id), "The order is deleted.");   // LynxActions; tells the user when it failed
await order.ReloadAsync();                                              // in both cases
```

## The menu

```html
<script src="_content/Lynxford.Blazor/lynx-nav.js"></script>   <!-- in <head>: a folded menu is folded from the first moment -->
```

```razor
<div class="lynx-shell">
    <LynxNav Side="LynxNavSide.Left">
        <Start><a href="">Logo <span class="lynx-nav__wide">not seen when folded</span></a></Start>
        <ChildContent>
            <LynxNavItem Href="orders" Title="Orders" Icon="@icon" Count="@waiting" CountHint="Nobody has taken them" />
            <LynxNavItem Href="chats" Title="Chats" Icon="@icon" Disabled Hint="The bot is not connected yet" />
        </ChildContent>
        <End><LynxNavItem Href="settings" Title="Settings" Icon="@icon" /></End>
    </LynxNav>
    <main>@Body</main>
</div>
```

- The page is the element right after the menu. `Side="LynxNavSide.Top"` puts the same items along the top.
- On the left the user folds it to its icons, and the browser remembers that; `Folds="false"` when items have none.
- `--lynx-nav` is its width, `--lynx-nav-folded` that of a folded one. Why it is so: [navigation](decisions/navigation.md).

## Tabs and pages

```razor
<LynxTabs @bind-Active="tab">
    <LynxTab Title="Files" Name="files" Count="3">…</LynxTab>
</LynxTabs>
<LynxPager @bind-Page="page" PageSize="50" Total="found.Total" />
```

- Outside a form a closed tab does not exist, so it loads nothing. Inside a form it is only hidden, and the form opens the
  one with a field to correct.

## Table and board

```razor
<LynxTextField @bind-Value="search" type="search" Live />
<LynxTable T="OrderRow" @ref="table" Key="o => o.Id" SortedBy="due" @bind-Selected="selected" OnRowClick="OpenAsync"
           Operation="q => new FindOrders(search, statuses, q.Sort, q.Descending, q.Skip, q.Take)" Highlight="@search">
    <ChildContent>
        <LynxColumn Title="Customer" Value="o => o.Customer" Sort="customer" />
        <LynxColumn Title="Ready by" Value="o => o.DueDate" Format="d" Sort="due" End />
        <LynxColumn Title="Status" Value="o => Labels.Status(o.Status)" Sort="status">
            <Header><LynxFilter @bind-Selected="statuses" Label="Status" Options="Labels.Statuses" Compact /></Header>
        </LynxColumn>
    </ChildContent>
    <RowActions><LynxMenu>…</LynxMenu></RowActions>
    <Footer>@context orders</Footer>
</LynxTable>
```

- The operation answers with a `PagedList<OrderRow>`. Rows already in memory: `Rows="orders"` instead of `Operation`.
- A changed filter needs no call; after a save or a delete, `table.ReloadAsync()`.
- Pages of 50 (`PageSize`), or `Virtual`: one long list that draws only the rows in sight. A row on its way has a grey bar in
  every cell.
- `Highlight` marks each word of the search in the columns with a `Value`; in a cell of your own use `<LynxHighlight Text="…" Find="@search" />`.
- The height is `--lynx-table-height` (70% of the window). `Fill` makes the table, or a board, as high as its
  parent, which needs a height or is a flex column. `PinFirst` keeps the first column in sight.
- Why so: [lists](decisions/lists.md).

```razor
<LynxBoard T="Order" TColumn="OrderStatus" Items="orders" Columns="Labels.Statuses" Column="o => o.Status"
           CanDrop="(o, to) => to != OrderStatus.New" OnMoved="m => MoveAsync(m.Item, m.To)">
    @context.Bike
</LynxBoard>
```

## Charts

```razor
<LynxChart Title="Duration" Items="points" Format="@(v => $"{v:0} ms")" Limit="1000" LimitText="Slow" />   @* a filled line *@
<LynxChart Title="Calls" Items="points" Kind="LynxChartKind.Bars" />
<LynxSparkline Title="Calls this week" Values="numbers" />                                               @* beside a number *@
<LynxShares Title="How calls ended" Items="parts" />
<LynxRanking Title="Time by operation" Items="operations" />
```

- An item is `new LynxChartItem("14:00", 320, "118 calls", LynxTone.Danger)`: the label, the value, a hint, a colour when it means something.
- `Tick = "25\nThu"` is a short label for the axis; `Mark = LynxChartMark.Now` sets today apart, `Quiet` makes a day off paler.
- A null value is a gap, not a zero. The app writes labels and units itself, in the user's language and time zone.
- `--lynx-chart` is the height; the width is that of the place. Why it is so: [charts](decisions/charts.md).

## Scheduler

```razor
<LynxScheduler T="TaskRow" @ref="scheduler" Operation="q => new ListTasks(q.From, q.To, assignee)" Day="t => t.DueDate" Time="t => t.DueTime"
               @bind-View="view" @bind-Weekends="weekends" ItemClass="Tone" OnOpen="OpenAsync"
               OnSlot="s => CreateAsync(s.Day, s.Time)" OnMoved="m => MoveAsync(m.Item, m.Day, m.Time)">
    @context.Title
</LynxScheduler>
```

- A month, a week or a day by hours. `Weekends="false"` leaves five wide days; the switch in the bar brings the other two back
  and says how many tasks they hold. The first day of the week comes from the culture.
- The operation is asked for the days in sight and answers with an `IReadOnlyList<T>`. Tasks the page already has: `Items`.
- `MoveAsync` saves (`LynxActions`) and calls `scheduler.ReloadAsync()`; until then the task stands where it was dropped.
- Two tasks at one hour stand one under the other and the hour grows. `FromHour`, `ToHour`: 8 and 20; an earlier or later task
  adds its own hour. `MaxItems`: how many a day of a month shows before "+3 more".
- Dragging needs a mouse: the day must also be a field in what `OnOpen` opens.
- Why so: [lists](decisions/lists.md).
