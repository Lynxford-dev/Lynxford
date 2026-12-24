# What can be checked by a machine is not left to a reviewer

The code should look as if a senior team wrote it, for people and for AI agents alike. A rule nobody checks is forgotten.

## Decision

- **Rules come from Microsoft's analyzers and fail the build.** Lynxford.Rules has no code: `AnalysisLevel = 10.0-recommended`, the threading
  analyzers, and a list of banned APIs that says what to use instead. The level is pinned, so a new SDK adds no rules by itself. Each rule
  and its source is in [rules](../rules.md); one without a source is dropped or marked as ours.
- **Strict from the start, relaxed one rule at a time** with a written reason. Lynxford builds itself with the same rules.
- **The structure of an app is checked by tests**, one line each, from Lynxford.Conventions. Old code is named as a known gap, and the
  list only shrinks: a name that is not needed any more fails the test. So does a check that finds nothing to check, because a wrong
  assembly would pass for ever.
- **Each entity is configured in its own file** (`IEntityTypeConfiguration<T>`). `OnModelCreating` applies them and nothing else: in one app it had
  grown to hundreds of lines. `ModelBuilder.Entity<T>()` is a banned API, so this fails the build wherever it is written.
- **Data tests run on SQL Server in Docker**, one container for the run and a database for each test. SQLite differs exactly where we have
  rules: row versions, error codes, comparison of text, temporal tables.

## Rejected

- **Marker interfaces** (`ICommand` with a static validator, `IProjection`). They prove that a piece exists, not that anyone uses it. *Wins when* the
  guarantee must hold in code without tests. `IOperation` is not one: the mediator dispatches on it.
- **Analyzers of our own.** The heaviest code to keep. *Wins when* a rule is about the inside of methods and no existing analyzer has it.
- **Sonar, Meziantou, Roslynator now.** One at a time, with a reason.
- **Lenient first.** Tightening later means hundreds of errors in finished code.
- **`ConfigureAwait(false)` everywhere** (CA2007). ASP.NET Core has no context to return to, and Blazor apps await all the way. *Wins when*
  Lynxford is used by apps that block on async code (WinForms, WPF).
- **A test that reads the IL of `OnModelCreating`.** The first version: forty clever lines that did not see helpers.
- **A configuration class for every entity.** EF configures a simple one by itself.
- **SQLite or EF InMemory in tests.** *Wins when* the apps leave SQL Server. **LocalDB** is only for Windows. **One database cleaned between
  tests** (Respawn) stops them running in parallel; *wins when* creating databases becomes the slow part.

## Worth knowing

- What a method does inside is seen by nobody's reflection: that a projection is used in the query is still reviewed.
- CA1515 is off in Razor projects: the compiler makes components public.
- The libraries themselves are not tied to SQL Server, only their tests.

Sources: [code analysis](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/overview),
[banned APIs](https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.BannedApiAnalyzers/BannedApiAnalyzers.Help.md),
[ConfigureAwait](https://devblogs.microsoft.com/dotnet/configureawait-faq/),
[choosing a testing strategy](https://learn.microsoft.com/ef/core/testing/choosing-a-testing-strategy).
