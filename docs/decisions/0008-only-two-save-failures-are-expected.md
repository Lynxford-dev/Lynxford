# 0008. Only two save failures are expected: concurrency and a taken unique value

Status: Accepted

## Context

`DbUpdateException` covers every save error: a foreign key, a string too long, a null in a required column, a broken
connection. A codebase that catches it everywhere and answers "someone changed the data, reload" turns bugs into a
message nobody logs. One app built before Lynxford had 34 such `catch` blocks.

## Decision

`db.SaveAsync(ct)` (Lynxford.Data) returns a `Result`:

- `DbUpdateConcurrencyException` → `Conflict`, code `Lynxford.Concurrency`;
- a unique index violation → `Conflict`, code `Lynxford.Duplicate`;
- the same on an index that declares `HasDuplicateMessage("…")` → `Conflict` with that text and no Lynxford code: it is
  the app's own message, so nothing has to translate it by code;
- anything else is thrown: it is a bug or an outage and goes to the log.

Unique violations are recognised by **EntityFramework.Exceptions**, which reads the provider's error codes for SQL
Server, PostgreSQL, SQLite and others. The app adds the package for its provider and calls `UseExceptionProcessor()`.

## Rejected

- **Catching `DbUpdateException`.** Hides bugs.
- **Reading SQL Server error numbers (2601, 2627) ourselves**, in a `Lynxford.Data.SqlServer` package. Ties Lynxford to one
  provider and to numbers we would have to maintain. *Wins when* EntityFramework.Exceptions stops being maintained.

## Sources

- https://learn.microsoft.com/ef/core/saving/concurrency
- https://github.com/Giorgi/EntityFramework.Exceptions
