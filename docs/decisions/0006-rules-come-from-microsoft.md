# 0006. The rules come from Microsoft's analyzers and docs, and fail the build

Status: Accepted

## Context

Lynxford should make code look like a senior team wrote it, for people and for AI agents. Rules we invent age badly and
are hard to defend. The .NET SDK already ships hundreds of Microsoft rules, but in the default mode "only a small number
of rules are enabled".

## Decision

- Package **Lynxford.Rules** carries no code: it turns on `AnalysisLevel = 10.0-recommended`, raises the Lynxford rules to
  errors, adds Microsoft's threading analyzers and banned-API analyzer, and a list of banned APIs, each with what to use
  instead. Every rule and its source is in [rules](../rules.md).
- A rule we cannot source is either dropped or written down as Lynxford's own choice.
- **Start strict, relax one rule at a time** with a written reason: in `.editorconfig` for a whole project, or
  `#pragma warning disable X // why` for one line. If one rule collects many exceptions, the rule is wrong.
- Lynxford builds itself with the same settings.

## Rejected

- **Writing our own analyzers first.** Almost every rule we wanted already exists. *Wins when* a rule is about code in
  method bodies and no existing analyzer covers it.
- **SonarAnalyzer, Meziantou, Roslynator now.** Good, but adding them before knowing how noisy the built-in set is
  would mix two problems. Add one at a time, with a reason.
- **Lenient first, tighten later.** Tightening later means hundreds of errors at once in finished code.
- **`ConfigureAwait(false)` on every `await` in Lynxford (CA2007).** Advised for general-purpose libraries, but it doubles
  every `await using` into two statements, and Lynxford's callers are ASP.NET Core and Blazor apps that await all the way:
  ASP.NET Core has no synchronization context, and in Blazor resuming on the renderer costs a hop, not a deadlock.
  *Wins when* Lynxford is used from apps that block on async code (WinForms, WPF, `.Result`), where a deadlock is possible.

## Consequences

- Building Lynxford with its own rules found two real problems (statics on `Result<T>`, public test helpers) and made us
  drop one rule we had added without checking (CA2007, above).
- `AnalysisLevel` is pinned (`10.0-recommended`), not `latest`: a new SDK must not add rules by itself.
- CA1515 is off in Razor projects: the Razor compiler makes components public, so the rule flagged every code-behind
  file of the stock `dotnet new blazor` template with nothing to fix. That template's only other finding was real:
  `DateTime.Now` in `Weather.razor`.

## Sources

- https://learn.microsoft.com/dotnet/fundamentals/code-analysis/overview
- https://github.com/microsoft/vs-threading/blob/main/docfx/analyzers/index.md
- https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.BannedApiAnalyzers/BannedApiAnalyzers.Help.md
- https://devblogs.microsoft.com/dotnet/configureawait-faq/
