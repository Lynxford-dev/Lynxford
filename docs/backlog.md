# Backlog

Needs seen in real projects, not built yet. Each entry says where the need came from, so the design starts from a real case.

## Cache

**First real need: a page that reads a slow government service live** (2026-12-22).

- Expanding a row asks the service for its details live; nothing is stored. Each expand waits seconds, and collapsing
  and reopening the same row, or another user opening it, asks again.
- Calls to the service share one global request pace, so repeated reads slow every other sync.
- The data changes at most once a day: the sync runs at night, or by hand.

What the cache has to do here:

- Key: every argument of the request, the page number included. Check access before reading the cache, never instead of it.
- Lifetime: until that record's next sync ends; a sync drops its entries.
- In memory is enough for one server. The values are personal data: never logged, and not put in a shared cache
  without encryption.

## Test assertions for results

**First real need: an existing app moving onto Lynxford.Core** (2026-12-22).

- `Failure` is nullable, so a test that expects a failure writes `r.Failure!.Kind.Should().Be(...)`: 225 lines of `!`
  in its tests. App code needs none (`IsSuccess` narrows it).
- FluentAssertions can't take `r.Failure?.Kind.Should()`: on a success the `?.` skips the assertion and the test passes.

What it has to do:

- `r.ShouldFail(FailureKind.Conflict)` (and `ShouldFail(kind, code)`, `ShouldSucceed()` returning the value): a
  success fails the test with a readable message, a failure of another kind shows the actual kind, code and message.
- A separate test-only package, so app projects don't reference a test framework.

## A dialog that recovers from a conflict

**First real need: dialogs that each edit one block of a page** (2026-12-22).

- Today a `Conflict` is shown as text plus «close the window and open it again»; the user reopens it by hand.
- Wanted: the dialog itself reloads the fresh record on `Conflict` and says someone else changed it, keeping what the
  user typed visible, so they decide. Never reload silently: that throws away their input.
- Done: a form asks whose version to keep ([0025](decisions/0025-a-form-sends-an-operation.md)); an action without a form tells the user
  and the page reloads ([0029](decisions/0029-a-page-loads-in-parts.md)).
- Meaningful once the entity is `IVersioned` and the update calls `ExpectVersion`; without a row version the last save
  wins and no conflict is raised.

## One context per operation, opened by the pipeline

**First real need: an update operation behind an access check** (2026-12-22). ADR 0017 deferred this until real update operations
read the same rows twice; the first one does.

- The client scope step loads the client to check access and drops it; the handler loads it again. Two contexts, two
  reads of one row, and a `FirstAsync` the reader must trust ("the scope found it").
- Wanted: the pipeline opens one context, the scope step, the data rules and the handler share it, and the handler gets
  the entity the scope already tracks. Also drops the `await using var db = …` line from every handler.

What the design has to answer:

- Retries: with `EnableRetryOnFailure` a retry must start on a fresh context, or the first attempt's tracked changes
  apply twice (the same rule `ExecuteInTransactionAsync` follows).
- Packages: `Lynxford.Operations` knows no EF (ADR 0010); the shared context lives in `Lynxford.Data` or a glue package.
- Not every operation touches the database (outside APIs): none may be forced to open a context.
- Handing it over: a scoped service, now that an operation has its own scope
  ([0024](decisions/0024-every-operation-has-its-own-scope.md)); an app without `AddOperationScopes` still needs an
  `AsyncLocal` or a parameter, since a circuit's scope outlives one call.
- Decide after more update operations move and count how many read twice.

## Deleting a user in one save

**First real need: an admin page that deletes users** (2026-12-23). That app keeps its own deletion.

- `UserManager.DeleteAsync` saves several times: the anonymized row first, then logins, roles, claims, passkeys, 2FA. A
  failure in between leaves a user who can't sign in but still has, say, a Google login, which stays taken.
- The app deletes more than Identity knows: memberships, assignments, a line in the admin log. All of it has to happen
  together or not at all.

What it has to do:

- One save (or one transaction) for the row and everything that hangs off it, with room for the app's own changes in it.
- `UserManager` saves in every call (`AutoSaveChanges` of the EF store), so either the calls run inside
  `ExecuteInTransactionAsync` on the store's own context, or a `DbContext` extension does the work without `UserManager`.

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

## Texts in the user's language

**Seen in real projects** (2026-12-23): two apps speak Ukrainian, and `Lynxford.Blazor`, `Data`, `Operations` and `Identity` answer in
English. Later, before the first app shows `Lynxford.Blazor` to its users.

- Proposed: .NET resources (`.resx`) inside each package, chosen for all of them by one line of the app,
  `CultureInfo.DefaultThreadCurrentUICulture`. `LynxTexts` stays, for an app's own words. A test: every English text is translated.
- Not a package of translations: it would depend on all the others, and an app would get packages it does not use.
- Until then the app sets `LynxTexts`, and replaces the failures of `Data` and `Operations` by their code. The three refusals of
  impersonation in `Identity` have no code of their own.

## Charts

**Seen in real projects** (2026-12-23): two charts drawn by hand in one app (a filled line over time, bars by day), and a planned
page of statistics in another (a filled line, small lines in tiles, shares by status). Later, not started.

- Proposed: a line (also the small one in a tile), bars and a bar of shares, drawn by the server as SVG in the theme's colours.
- What takes thought: round numbers on the axis, the hint under the pointer, a phone's width, a table of the values for a screen
  reader.
- A library when zoom, thousands of points or many kinds of charts are needed: ECharts is Apache 2.0. ApexCharts is free only
  below a yearly revenue, so a public library cannot bring it along.

## Left out of the first form

Each waits for a page that needs it ([0025](decisions/0025-a-form-sends-an-operation.md)):

- A button that stays disabled until a phrase is typed, for a dangerous action.
- A "show password" button, the number of errors on a tab.
- On a conflict, show field by field what the other person changed.
- A form whose operation needs asynchronous work before the send (a secret encrypted in the browser): `Operation` is
  synchronous.

## Left out of the table

Each waits for a page that moves onto `LynxTable` and needs it ([0030](decisions/0030-own-table-in-markup.md)):

- Columns the user resizes, hides or reorders, and an order and filters kept for the next visit.
- Editing in the cells.
- Ticking a range of rows with Shift.
- Dragging a card with a finger.
- Rows of a `Virtual` table kept for scrolling back: now they are asked for again.

## Left out of the date field

- A range of dates in one field, several months side by side. Two fields with `Min` and `Max` do for now.

## Left out of the scheduler

Each waits for an app that needs it ([0033](decisions/0033-own-scheduler.md)):

- Tasks with a length, and over several days.
- Holidays marked in the days, beside the weekend.
