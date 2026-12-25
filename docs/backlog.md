# Backlog

Needs seen in real projects, not built yet. Each entry says where the need came from, so the design starts from a real case.

## Two places reach into Microsoft's classes by reflection

**Accepted for now, to be looked at again** (2026-12-23). Both work and are covered by tests, but Microsoft promises neither.

- **Deleting a user**, `LynxfordUserManager.DeleteAsync` and `RemoveTokensAsync`: `AutoSaveChanges` and `Context` of Identity's store,
  and `DbContext.Set`, are found by name, because the store is generic over the app's types ([identity](decisions/identity.md)).
  When the two members are not found, the user is still anonymized, but step by step instead of in one save, and the external tokens
  stay. Without reflection: `AddLynxford` learns the type of the app's `DbContext`.
- **A letter in one file**, `LetterRoot.Draw`: calls the protected `ComponentBase.BuildRenderTree` through `UnsafeAccessor`. If it is
  renamed, such letters are not drawn. Without it: a base class for letters, or a separate view, which already works.

Look again at every new major version of .NET, and when either place has to change anyway.

## No nullable enums

**First real need: an operation a form fills in** (2026-12-23). Decided, not built.

- `public TaxGroup? TaxGroup { get; set; } = TaxGroup.Group3;` does not compile: with the `?` the name means the property, not
  the enum, so the default needs a longer path to the type. Without the `?` it is fine.
- Wanted: an enum that may be absent has `None = 0`, and no property is `SomeEnum?`.

What it has to do:

- A convention, `EnumsAreNotNullable(assembly, except)`, called from the app's test like the others. An app whose database
  already stores 0 for a real value does not call it: adding `None = 0` there changes what every stored row means.
- Decide which types it reads: entities and operations for sure. In a filter, null means "any", which is not `None`.
- A list of choices built with `Enum.GetValues` shows `None` too; the select field has to leave it out.

## Charts

**Seen in real projects** (2026-12-23): two charts drawn by hand in one app (a filled line over time, bars by day), and a planned
page of statistics in another (a filled line, small lines in tiles, shares by status). Later, not started.

- Proposed: a line (also the small one in a tile), bars and a bar of shares, drawn by the server as SVG in the theme's colours.
- What takes thought: round numbers on the axis, the hint under the pointer, a phone's width, a table of the values for a screen
  reader.
- A library when zoom, thousands of points or many kinds of charts are needed: ECharts is Apache 2.0. ApexCharts is free only
  below a yearly revenue, so a public library cannot bring it along.

## Left out of the first form

Each waits for a page that needs it ([forms](decisions/forms.md)):

- A button that stays disabled until a phrase is typed, for a dangerous action.
- A "show password" button, the number of errors on a tab.
- On a conflict, show field by field what the other person changed.
- A form whose operation needs asynchronous work before the send (a secret encrypted in the browser): `Operation` is
  synchronous.

## Left out of the table

Each waits for a page that moves onto `LynxTable` and needs it ([lists](decisions/lists.md)):

- Columns the user resizes, hides or reorders, and an order and filters kept for the next visit.
- Editing in the cells.
- Ticking a range of rows with Shift.
- Dragging a card with a finger.
- Rows of a `Virtual` table kept for scrolling back: now they are asked for again.

## Left out of the date field

- A range of dates in one field, several months side by side. Two fields with `Min` and `Max` do for now.

## Left out of the scheduler

Each waits for an app that needs it ([lists](decisions/lists.md)):

- Tasks with a length, and over several days.
- Holidays marked in the days, beside the weekend.

## Files attached to a letter

Not built with Lynxford.Email: nobody has asked for it yet, a letter links to the file. When somebody does: the file's bytes
must not sit in the journal for 90 days, so the letter should hold a reference that is read when it is sent.

## Notices when the site is closed

Not built with Lynxford.Notifications: nobody has asked for it yet ([notifications](decisions/notifications.md)). Until then a letter is
what reaches somebody who has no page open.

- Wanted later: a push from the browser, and from the site installed as an app (PWA) on a phone.
- It is one more channel beside the letters: the kinds of notices, who gets them and the settings stay as they are.
- What it takes: a service worker, permission asked on a click, a subscription stored for each device and removed when it dies.
- An iPhone allows it only for a site added to the home screen.

## A page of timings

The numbers are collected ([timings](decisions/timings.md)); the page with charts waits for `Lynxford.Blazor` to have
charts. `OperationTimings` already gives the summary and the problems; a chart over time also needs the totals hour by hour.

## Found by the first page moved onto the packages

**One page with a table, its filters, one form in a dialog and one letter** (2026-12-24). The app keeps its own version of what does
not fit. An entry moves into a package when a second app needs the same.

Differs from app to app, stays in the app for now:

- A filter that ends with a button: `LynxFilter` has only "Clear", and its content cannot close it. The app built its own on `LynxPopup`.
- A table whose sort is in the address: `LynxTable` takes the first sort but does not tell the page the next one. Sorting rows by a
  value also breaks rows that belong together (a parent and its children).
- An empty table that offers a button, not only a text.
- "Cancel" beside the main button: `LynxDialog` puts it at the far left, and the app moves it with its own CSS.
- WebP pictures in a letter: `LetterPicture` refuses them, rightly, so an app that stores WebP logos sends letters without them.
- The line of text a mail program shows after the subject is not on `RenderedLetter`, so an app's own gallery cannot show it.
- A bank named while its account number is still being typed: `LynxPick` has no row that only informs, so the name comes on leaving the field.
- More than a line of text under a dialog's title, such as a link or a tag: `LynxDialog` takes only a string `Subtitle`.
- Numbered pages: `LynxPager` shows the range and two arrows.
- A name for each sample of a letter: in a gallery six samples of one letter differ only by their subjects.

## Comments and feedback from users

**Wanted, worth doing** (2026-12-24), not designed. Small: a user says inside the app what they like and what they do not, and the people
who build the app get it.

- To decide first: how to ask without getting in the way (a button that is always there, or a question after something is done), and
  where the answers go: a page in the app, a letter, or both.
