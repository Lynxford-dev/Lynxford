# 0001. Expected failures are a `Result`, not exceptions

Status: Accepted

## Context

An action fails in two different ways. *Expected*: the input is wrong, the thing does not exist, the caller may not do
it, someone saved first. *Unexpected*: a bug or an outage. The caller must handle the first kind every time; nobody can
handle the second on the spot. Microsoft's guidance says the same: "Check for error conditions in code if the event
happens routinely", and "Design classes so that exceptions can be avoided".

## Decision

- An action returns `Result` or `Result<T>`. A failure is a `Failure`: a `Kind` the UI branches on, a `Code` for the
  rare caller that must tell two failures of one kind apart, a `Message` for the user, and the `Errors` of a validation
  failure — every broken field at once.
- A `Failure` converts to a result implicitly, so an action writes `return Failure.NotFound("…")`.
- Factories live on the non-generic `Result` (`Result.Ok(id)`, `Result.Fail<T>(…)`): CA1000 forbids static members on
  generic types, and the call is shorter.
- One chain step exists: `Then(() => value)`, the last line of an action that answers with a value
  (`return await db.SaveAsync(ct).Then(() => client.Id);`). It takes a value, never another step that can fail: steps are
  written one under another with an early return, which reads in order and stops in a debugger. No `Match`, no `Bind`.
- Bugs and outages stay exceptions and go up to one place that logs them.

## Rejected

- **Exceptions for expected failures.** The caller cannot see from the signature that it must handle them, and a
  `catch` far away turns a bug into a message. *Wins when* the code is a library whose callers are not ours and the
  .NET convention (exceptions plus `Try…` methods) is what they expect.
- **ErrorOr / FluentResults.** ErrorOr is close (kinds, codes, several errors) and maintained, but two thirds of it is
  `Then`/`Match` chains, it has no plain non-generic result, and as a `record struct` its `default` reads as a success.
  *Wins when* a team already writes that functional style.
- **A single error per failure.** Forms then show one problem at a time.

## Consequences

- No Microsoft document prescribes a `Result` type: this is community practice built on Microsoft's advice, and it is
  marked as Lynxford's own choice in [rules](../rules.md).
- `Failure` defines its own equality so two failures with the same field errors are equal in a test.

## Sources

- https://learn.microsoft.com/dotnet/standard/exceptions/best-practices-for-exceptions
- https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1000
- https://github.com/amantinband/error-or
