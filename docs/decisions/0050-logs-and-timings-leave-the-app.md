# 0050. Logs and timings leave the app; they are not stored in its database

Status: Accepted. Completes the telemetry step of [0014](0014-operations-go-through-one-pipeline.md).

## Context

`TelemetryBehavior` times every operation and hands the time to .NET's `ActivitySource` and `Meter`. Nothing listens to them by
default, so the numbers were made and thrown away. The question was whether to keep them, and the logs, in the app's database.

Measured in the first app on Lynxford, over 14 days: about 102 000 log lines did reach its error tracker, and 97 800 of them were
the text of SQL commands. Operation timings: none, only HTTP requests, where a whole Blazor Server tab is one request
several minutes long. So the logs were collected but hard to read, and the timings were missing.

## Decision

- **Lynxford reports in .NET's standard way and stores nothing.** The app connects a receiver with OpenTelemetry, in its
  `Program.cs` ([guide](../guide.md#where-logs-and-timings-go)). Any receiver works: Sentry, Grafana, Application Insights.
- **No package for the connection.** It is a dozen lines, different for every receiver.
- **An exception marks the operation as an error**, with the exception's type and never its message, which may carry
  personal data. An expected failure is not an error: its kind is in `operation.outcome`. A caller who cancelled is
  `cancelled`, not `exception`.
- **SQL text is not logged in normal work**: `"Microsoft.EntityFrameworkCore": "Warning"`.

## Rejected

- **A log table in the app's database.** The log is needed most when the database is down, and then it cannot be written.
  Every operation would add a write, backups would carry the logs, and a search page, a retention job and alerts would
  have to be built. *Wins when* the app may send nothing outside its server; then a log server beside it (Seq, Loki)
  still comes first.
- **A table of timings with an admin page.** The same receiver already draws the median, the 95th percentile and the
  slowest calls. *Wins when* customers, not developers, have to see the numbers.
- **What people did, taken from logs.** Who blocked whom, or which letter was sent, is business data: it is saved with the
  change it describes, in its own table. Logs may be lost or expire.

## Consequences

- With Sentry, `UseOtlp()` turns off its own request and SQL spans; OpenTelemetry's instrumentation packages replace them.
- Sentry takes traces, not OpenTelemetry metrics, so there the time comes from the operation's span. The histogram
  `app.operation.duration` is for receivers that take metrics.
- Checked by hand in a Blazor Server app on .NET 10 with a stand-in for Sentry's address: each click is a trace of its own
  with the operation inside. The SignalR spans are only noise, so the guide turns them off.

## Sources

- https://learn.microsoft.com/dotnet/core/diagnostics/observability-with-otel
- https://docs.sentry.io/platforms/dotnet/tracing/instrumentation/opentelemetry-otlp/
- https://opentelemetry.io/docs/specs/semconv/general/recording-errors/
