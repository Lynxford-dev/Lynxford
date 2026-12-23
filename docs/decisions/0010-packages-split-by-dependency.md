# 0010. Packages are split by what they make you depend on and where they go

Status: Accepted. The packages that came later, by the same rule, are in the [README](../../README.md).

## Context

Lynxford has pieces with very different dependencies and destinations: `Result` needs almost nothing, the data helpers need
EF Core, the rules are build settings for every project, the conventions are test code that must never reach the
running app.

## Decision

| Package | Depends on | Goes into | What it is |
|---|---|---|---|
| **Lynxford.Core** | FluentValidation | any project | `Result`, `Failure`, and `ToFailure()` for a FluentValidation result |
| **Lynxford.Data** | EF Core, EntityFramework.Exceptions | projects with a database | soft delete, audit stamps, collection sync, `SaveAsync`, transactions |
| **Lynxford.Rules** | analyzer packages, build only | every project | rules checked while building; no code |
| **Lynxford.Conventions** | nothing (recognises types by name) | the test project only | the app's structure checked in tests |
| **Lynxford.Blazor** | ASP.NET Core components | the UI project (planned) | components, field errors in forms, dialog error boundary |
| **Lynxford.Email** | Lynxford.Data, Hangfire.Core, ASP.NET Core | the server project | letters as `.razor`, a queue with retries, a journal ([0041](0041-a-letter-is-saved-before-it-is-sent.md)) |
| **Lynxford.Email.Blazor** | Lynxford.Email, Lynxford.Blazor | the UI project | the gallery and the journal ([0044](0044-mail-pages-are-a-separate-package.md)) |

Names say what a package is for, not how it works. One namespace per package, so a user writes one `using`.

## Rejected

- **One package for everything.** Every project would carry EF Core; convention code would ship inside the app.
  *Wins when* Lynxford only ever serves one kind of app and the template adds everything anyway.
- **Rules and conventions in one package.** Either the convention code would reach the running app, or the rules would
  reach only the test project.
- **A separate Lynxford.Validation package for `ToFailure()`,** so Core depends on nothing. It cost a reference, a version,
  a test project and a second `using` for ten lines — while every app on Lynxford validates with FluentValidation
  ([0003](0003-validator-checks-the-request-only.md)), and FluentValidation 12 has no dependencies of its own on .NET 8+.
  *Wins when* Lynxford serves projects without FluentValidation, or FluentValidation starts pulling dependencies.
- **Names by mechanism** (Lynxford.Analyzers, Lynxford.Testing). They read as the same thing.
