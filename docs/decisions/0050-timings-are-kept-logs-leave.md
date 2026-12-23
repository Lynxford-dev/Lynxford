# 0050. Timings are kept in the app's database as totals; logs leave the app

Status: Accepted. Completes the telemetry step of [0014](0014-operations-go-through-one-pipeline.md).

## Context

`TelemetryBehavior` times every operation and hands the time to .NET's `ActivitySource` and `Meter`. Nothing listens to them by
default, so the numbers were made and thrown away.

An outside service can receive them, but it has limits: over the quota the data is dropped, and it is kept for weeks. An app on
a free plan should not spend that quota on every click. The logs do reach such a service already: in the first app on Lynxford,
102 000 lines in 14 days, of which 97 800 were the text of SQL commands, nearly all from a developer's machine.

## Decision

- **`Lynxford.Operations` depends on no receiver.** After every operation the pipeline tells each `IOperationRecorder`. The
  standard `ActivitySource` and `Meter` stay for an app that wants OpenTelemetry.
- **`Lynxford.Timings` is such a recorder and keeps the numbers in the app's own database**, in two tables of the schema `timings`:
  - **Totals**: per hour, operation, outcome and step of duration, how many calls, their time and the slowest. The steps make
    the 95th percentile possible. 90 days.
  - **Problems**: each slow or throwing call on its own, with its time and user, 20 per operation a minute at most. 30 days.
- **A click never waits for the database.** A call adds to a number in memory; once a minute, and when the app stops, a
  background service writes them. A database that is down only delays the write.
- **No arguments and no exception text**: both may be personal data. The exception's type is kept.
- **Logs and exceptions go outside** (Sentry, Seq). SQL text is not logged: `"Microsoft.EntityFrameworkCore": "Warning"`.
- In a trace, an exception marks the operation as an error. An expected failure is not an error, its kind is in
  `operation.outcome`; a caller who cancelled is `cancelled`.

## Rejected

- **A row for every call.** A write per click and millions of rows, to answer questions the totals answer. *Wins when* one
  has to ask about single fast calls.
- **Timings in the outside service only.** Its quota and its retention decide what is known. *Wins when* the app has a paid plan
  and wants SQL and HTTP inside each operation; the guide shows how to connect it.
- **A log table in the app's database.** The log is needed most when the database is down, and then it cannot be written.
  *Wins when* the app may send nothing outside its server; then a log server beside it (Seq, Loki) still comes first.
- **Listening to our own `Meter`.** No interface needed, but it is one for the whole process and knows neither the user nor
  the exception.
- **Part of Lynxford.Operations.** It would bring EF Core to every app with a pipeline ([0010](0010-packages-split-by-dependency.md)).
- **What people did, taken from logs or timings.** Who blocked whom is business data: it is saved with the change it describes.

## Consequences

- A crash loses the last minute.
- The 95th percentile is the slowest call of its step, so it may be up to twice too high (three times above 10 seconds),
  usually far less, and never too low.
- `ICurrentUserId` must answer null in the background, as its contract says: the write is a save like any other.
- The tables come with an app's migration.
- No page yet: `OperationTimings` reads the numbers, and checks no permission itself.

## Sources

- https://learn.microsoft.com/dotnet/core/diagnostics/observability-with-otel
- https://learn.microsoft.com/ef/core/saving/execute-insert-update-delete
- https://docs.sentry.io/pricing/
