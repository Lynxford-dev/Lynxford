# Timings are kept in the app's database as totals; logs leave the app

An outside service has quotas and forgets in weeks. In the first app 97 800 of 102 000 log lines in 14 days were the text of SQL.

## Decision

- **Lynxford.Operations depends on no receiver**: the pipeline tells each `IOperationRecorder`. .NET's `ActivitySource` and `Meter` stay for OpenTelemetry.
- **Lynxford.Timings is such a recorder**, with two tables in the app's database: **totals** per hour, operation, outcome and step of duration (90 days), and
  **problems**, each slow or throwing call with its user, 20 per operation an hour at most (30 days).
- **A click never waits for the database.** A call adds to numbers in memory; they are written once a minute, and after everything else in the app has stopped.
- **No arguments and no text of an exception**: both may be personal data.
- **Logs and exceptions go outside** (Sentry, Seq). The text of SQL is not logged.
- **The page is a package of its own**, Lynxford.Timings.Blazor: a server without Blazor keeps timings too. It has one permission, `TimingsPermissions.Read`,
  and the app does not start when nobody checks it.
- **The app gives the page the names of the users.** The timings know only an id, and whose table it is in is the app's business.
- **Times on the page are no finer than an hour ago**: the totals know only the hour.
- An expected failure is not an error in a trace; a cancelled call is `cancelled`.

## Rejected

- **A row for every call.** *Wins when* one has to ask about single fast calls.
- **Only the outside service.** *Wins when* the plan is paid and SQL and HTTP inside an operation are wanted.
- **A log table in the database.** The log is needed most when the database is down. *Wins when* nothing may leave the server.
- **Listening to our own `Meter`.** It knows neither the user nor the exception.
- **What people did, taken from timings.** Who blocked whom is business data, saved with the change.
- **A line that says "it breaks now" or "all is well".** The red bars and the column "Last" say it already.

## Worth knowing

- A crash loses the last minute. The 95th percentile may be up to twice too high (three times above 10 seconds), never too low.
- An operation nested in a class is named with it: `Orders.Create`.
- `ICurrentUserId` answers null in the background. `OperationTimings` checks no permission itself.

Source: [observability](https://learn.microsoft.com/dotnet/core/diagnostics/observability-with-otel).
