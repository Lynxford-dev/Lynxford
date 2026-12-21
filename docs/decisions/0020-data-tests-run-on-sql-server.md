# 0020. Data tests run on SQL Server in Docker, not SQLite

Status: Accepted

## Context

Lynxford.Data's tests ran on SQLite in memory: real SQL, fast, no setup. But every app on Lynxford runs on SQL Server,
and SQLite differs exactly where Lynxford has rules: a `rowversion` column is never generated, unique-violation error
codes are different, string comparison is case-sensitive, `DateTimeOffset` cannot be sorted, temporal tables do not
exist ([0009](0009-no-change-log.md)). A concurrency token (`rowversion`) could not be tested on SQLite without a
test-only trigger standing in for the database.

CleanArchitectureWithBlazorServer runs its integration tests on SQL Server (LocalDB, reset with Respawn).

## Decision

- `Lynxford.Data.Tests` runs on **SQL Server 2022 in Docker** through Testcontainers.MsSql. The image tag is pinned.
- One container for the whole test run, started by the first test that needs it (`SqlServer.NewDatabaseAsync`).
  Every test gets its own database on it (`TestDatabase`), so tests stay independent and run in parallel.
- Databases are not dropped: they go with the container, which Testcontainers removes when the test process ends.
- Running the tests needs Docker. GitHub's `ubuntu-latest` runners have it.
- The library code stays provider-neutral (EntityFramework.Exceptions, [0008](0008-only-two-save-failures-are-expected.md));
  only its tests are on one provider.

## Rejected

- **SQLite in memory.** See above. *Wins when* Lynxford's apps stop being on SQL Server, or the tests must run where
  Docker cannot.
- **EF InMemory.** Runs no SQL at all: hides translation and constraint errors.
- **LocalDB.** Windows only; CI runs on Linux. *Wins when* Docker is not allowed on a developer machine.
- **One database reset between tests (Respawn).** Faster per test, but a new package and tests that cannot run in
  parallel. *Wins when* creating a database per test becomes the slow part of the run.

## Sources

- https://learn.microsoft.com/ef/core/testing/choosing-a-testing-strategy
- https://dotnet.testcontainers.org/modules/mssql/
