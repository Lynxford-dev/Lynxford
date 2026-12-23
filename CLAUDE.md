# Lynxford — rules for working in this repository

Lynxford is a set of small public .NET libraries (MIT) and, later, a project template. It is also a learning project:
**the code must read like an example** — short, obvious, nothing clever without a reason written next to it.

## Layout

```
src/Lynxford.<Package>/            one folder per NuGet package
tests/Lynxford.<Package>.Tests/    its tests, folders mirroring the package's folders
samples/Lynxford.Blazor.Demo/      every Blazor component on a page, to look at and to test in a browser
samples/Lynxford.Email.Demo/       letters, retries and the mail admin pages; needs neither Docker nor a mail server
Directory.Build.props              every project: net10.0, Nullable, TreatWarningsAsErrors, code style in build
src/Directory.Build.props          libraries: package metadata, XML docs required
tests/Directory.Build.props        test projects: xUnit, never packed
Directory.Packages.props           every package version — a csproj never states one
.editorconfig                      the style rules; :warning ones fail the build
docs/guide.md                      how an app on Lynxford writes an operation
docs/rules.md                      every rule with its source and what checks it
docs/decisions/                    one record per decision: what, what was rejected, when the rejected option wins
```

Lynxford builds itself with its own rules: the root `Directory.Build.props` imports `src/Lynxford.Rules/buildTransitive`.
A decision that changes how code is written gets a new record in `docs/decisions/` in the same commit.

## Code

- **One namespace per package** (`Lynxford`, `Lynxford.Data`, `Lynxford.Conventions`): a user writes one
  `using`. Folders group files by feature (`Auditing/`, `SoftDelete/`) for navigation only — the namespace does not
  repeat them. Split a sub-namespace off only for rarely used types in a big package.
- **One type per file**, the file named after the type. `Result<T>` lives in `ResultOfT.cs`.
- **Public API carries XML docs** (the build fails without them): one sentence on what it is or does, from the
  user's side. Inside methods: no comments, except a short *why* where the code cannot say it.
- **Internal by default.** Public is a promise to every user; make a type public only when a user needs to name it.
- **Expected failures are `Result` / `Failure`**, never exceptions. Exceptions are for bugs and outages.
- **Async all the way** for I/O; no `.Result`, `.Wait()`, `async void`.
- **No new dependency** for what a few lines do. A package version goes into `Directory.Packages.props`.
- Private fields camelCase without `_`; constants and static readonly fields PascalCase (enforced).

## Tests

- Every behaviour a user relies on has a test; the test name is a sentence about that behaviour:
  `Removing_keeps_the_row_and_marks_it_deleted`.
- Data tests run on **SQL Server in Docker** (`TestDatabase`, a database per test on one container), never SQLite or
  EF InMemory — they hide what SQL Server does differently ([0020](docs/decisions/0020-data-tests-run-on-sql-server.md)).
  Running them needs Docker.
- A test that proves something at compile time (nullability) says so in a one-line comment.

## Missing rails

Lynxford grows from real use, not from guesses. While working here or in an app on Lynxford, notice where a rail is missing:
the same few lines written a third time, a rule only a reviewer can catch, a mistake the build lets through. Say so in
one line in your answer (what, where, how a rail would catch it) — do not build it unasked. Already known and waiting
for a project that needs them: a role → permission map behind the pipeline's permission check, a system identity for
jobs and imports that send operations, query caching through the pipeline (where it pays and what it costs in memory
and database load is still to discuss), entity auto-registration (a source generator that writes the `DbSet` properties from the `IEntity`
types, so `db.Clients` stays), loading an operation's data once (a context opened by the pipeline and shared by data
rules and handler — waits for real updates to show double reads), generic operations for look-alike reference entities
(with an entity query contract), a sample app / template, CA1848 and CA2000 severity, a
string user id (Identity), transaction overloads, a simpler query guard, finding entities from `IModel` and
`SuppressMessage`/`NoWarn` in conventions.

## Versions and publishing

- `0.x` until the API settles: anything may change.
- A pushed tag publishes: `v0.2.0` a release, `v0.2.0-preview.1` a prerelease, from any branch. The version is
  the tag — nobody edits `<Version>` and nothing bumps it automatically. A push to `main` only builds and tests.
- GitHub Actions are pinned by commit SHA, the tag in a comment beside it.
- One commit per logical change; the message says what changed for a user of the library.
