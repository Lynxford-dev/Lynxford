# Backlog

Needs seen in real projects, not built yet. Each entry says where the need came from, so the design starts from a real case.

## Cache

**First real need: AccountingCRM, client page → «ДПС: розрахунки й листи» → «Розрахунки з бюджетом»** (2026-12-22).

- Expanding a personal account asks ДПС for its operations live (`ITaxCabinetService.GetOperationsAsync` →
  `TaxOperationsPanel`); nothing is stored. Each expand waits seconds for the cabinet, and collapsing and reopening the
  same row, or another accountant opening it, asks again.
- ДПС calls share one global request pace, so repeated reads slow every other client's sync.
- The data changes at most once a day: the sync runs at night, or by hand.

What the cache has to do here:

- Key: client + year + office + account + page. Check access before reading the cache, never instead of it.
- Lifetime: until that client's next sync ends; a sync drops the client's entries.
- In memory is enough for one server. The values are a client's tax data: never logged, and not put in a shared cache
  without encryption.

## Test assertions for results

**First real need: AccountingCRM moving onto Lynxford.Core** (2026-12-22).

- `Failure` is nullable, so a test that expects a failure writes `r.Failure!.Kind.Should().Be(...)`: 225 lines of `!`
  in ACRM's tests. App code needs none (`IsSuccess` narrows it).
- FluentAssertions can't take `r.Failure?.Kind.Should()`: on a success the `?.` skips the assertion and the test passes.

What it has to do:

- `r.ShouldFail(FailureKind.Conflict)` (and `ShouldFail(kind, code)`, `ShouldSucceed()` returning the value): a
  success fails the test with a readable message, a failure of another kind shows the actual kind, code and message.
- A separate test-only package, so app projects don't reference a test framework.

## A dialog that recovers from a conflict

**First real need: AccountingCRM, client page block dialogs (`BlockDialog`)** (2026-12-22).

- Today a `Conflict` is shown as text plus «close the window and open it again»; the user reopens it by hand.
- Wanted: the dialog itself reloads the fresh record on `Conflict` and says someone else changed it, keeping what the
  user typed visible, so they decide. Never reload silently: that throws away their input.
- One place (the dialog shell or the action button in the planned `Lynxford.Blazor`), not an `.OnConflict(...)` after
  every `Send`.
- Meaningful once the entity is `IVersioned` and the update calls `ExpectVersion`; without a row version the last save
  wins and no conflict is raised.

## One context per operation, opened by the pipeline

**First real need: AccountingCRM, `UpdateClientBank`** (2026-12-22). ADR 0017 deferred this until real update operations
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
- Handing it over: an `AsyncLocal` or a parameter, never a scoped field — a circuit's scope outlives one call.
- Decide after more update operations move (AccountingCRM's client module is next) and count how many read twice.
