# Expected failures are a `Result`; everything else is an exception

An action fails in two ways. *Expected*: the input is wrong, the thing does not exist, the caller may not, someone saved first; the caller has
to handle it every time. *Unexpected*: a bug or an outage; nobody can handle it on the spot.

## Decision

- An action returns `Result` or `Result<T>`. A `Failure` has a `Kind` the UI branches on, a `Code` for the rare caller that must tell two
  failures of one kind apart, a `Message` for the user, and the `Errors` of a validation failure: every broken field at once.
- A `Failure` converts to a result by itself (`return Failure.NotFound("…")`). Factories live on the non-generic `Result`: CA1000 forbids statics
  on generic types, and the call is shorter.
- One chain step, `Then(() => value)`: the last line of an action that answers with a value. Steps that can fail stand one under another
  with an early return, which reads in order and stops in a debugger. No `Match`, no `Bind`.
- **Only two failures of a save are expected.** `db.SaveAsync(ct)` answers `Conflict` when somebody saved first (`Lynxford.Concurrency`) and
  when a unique value is taken (`Lynxford.Duplicate`, or the app's own text from `HasDuplicateMessage`). Anything else is thrown: a
  `catch (DbUpdateException)` everywhere turns bugs into a message nobody logs. One earlier app had 34 of them.
- A taken value is recognised by EntityFramework.Exceptions; the app adds the package of its database and `UseExceptionProcessor()`.

## Rejected

- **Exceptions for expected failures.** The signature does not say that the caller must handle them. *Wins when* the code is a library
  for strangers, who expect .NET's convention.
- **ErrorOr, FluentResults.** Mostly `Then`/`Match` chains; ErrorOr has no plain result without a value, and its `default` reads as a success.
  *Wins when* the team already writes that style.
- **One error per failure.** A form then shows one problem at a time.
- **Turning every exception into a failure in the pipeline.** It hides bugs.
- **Reading SQL Server's error numbers ourselves.** Ties us to one database. *Wins when* EntityFramework.Exceptions is no longer maintained.

## Worth knowing

- No Microsoft document prescribes a `Result` type: it is our choice, built on their advice.
- Two failures with the same errors are equal, so a test compares them directly.

Sources: [exceptions](https://learn.microsoft.com/dotnet/standard/exceptions/best-practices-for-exceptions),
[CA1000](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1000),
[EF concurrency](https://learn.microsoft.com/ef/core/saving/concurrency), [EntityFramework.Exceptions](https://github.com/Giorgi/EntityFramework.Exceptions).
