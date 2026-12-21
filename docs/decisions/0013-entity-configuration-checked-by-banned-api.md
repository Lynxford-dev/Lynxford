# 0013. Configuring an entity in `OnModelCreating` is a banned API, not an IL-reading test

Status: Accepted. Supersedes the check in [0012](0012-entity-configuration-in-its-own-file.md); the rule itself stands.

## Context

0012 checked its rule with `LynxfordConventions.EntitiesAreConfiguredInTheirOwnFiles`, which read `OnModelCreating`'s IL
with a hand-written opcode parser — about forty lines nobody should have to read, for a style rule. An outside review
called it the one piece of "clever without a reason" in the repo, and it saw only calls written in `OnModelCreating`
itself.

## Decision

`ModelBuilder.Entity<T>()` and `ModelBuilder.Entity<T>(Action<…>)` are in Lynxford.Rules' `BannedSymbols.txt`. Any call
fails the build (RS0030), wherever it is written — `OnModelCreating`, a helper, a test.
`IEntityTypeConfiguration<T>.Configure` gets an `EntityTypeBuilder<T>` and never needs them. Lynxford's own conventions use
the non-generic `Entity(Type)`, which stays allowed.

## Rejected

- **The IL-reading test.** Clever, long, and blind to helpers. *Wins when* never: the banned API does more with less.
- **A Roslyn analyzer.** Same result as the banned API, plus a project to maintain.

## Consequences

- A configuration helper can no longer call `modelBuilder.Entity<T>()`; it takes an `EntityTypeBuilder<T>` instead.
- A place that really needs it says why in `#pragma warning disable RS0030`.

## Sources

- https://learn.microsoft.com/ef/core/modeling/#grouping-configuration
- https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.BannedApiAnalyzers/BannedApiAnalyzers.Help.md
