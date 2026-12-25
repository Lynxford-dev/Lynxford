# Packages are split by what they make you depend on, and used in one version

## Decision

| Package | Depends on | Goes into |
|---|---|---|
| **Lynxford.Core** | FluentValidation | any project |
| **Lynxford.Data** | Core, EF Core, EntityFramework.Exceptions | projects with a database |
| **Lynxford.Operations** | Core, Mediator | projects with operations |
| **Lynxford.Identity** | Data, ASP.NET Core Identity | the server project |
| **Lynxford.Timings** | Data, Operations | the server project |
| **Lynxford.Timings.Blazor** | Timings, Blazor | the UI project |
| **Lynxford.Blazor** | Operations, ASP.NET Core | the UI project |
| **Lynxford.Email** | Data, Hangfire.Core, ASP.NET Core | the server project |
| **Lynxford.Email.Blazor** | Email, Blazor | the UI project |
| **Lynxford.Notifications** | Data | the server project |
| **Lynxford.Notifications.Blazor** | Notifications, Blazor | the UI project |
| **Lynxford.Rules** | analyzers, build only | every project |
| **Lynxford.Conventions** | Core; knows the rest by name | the test project |

- Names say what a package is for, not how it works. One namespace for each, so one `using`.
- **A package asks for the others in exactly its own version** (`[0.2.0]`). They use each other's internals, and "0.2 or newer" would allow a
  mixture nobody built. They are released together, by one tag.
- **The name is Lynxford**: the package ids, the prefix on nuget.org, the domain and the GitHub organization could all be had.

## Rejected

- **One package for everything.** Each project would carry EF Core. *Wins when* there is only one kind of app.
- **Rules and conventions together.** Test code would reach the app, or the rules only the tests.
- **A package for `ToFailure()` alone.** Ten lines; every app validates with FluentValidation. *Wins when* some do not.
- **Only public types between packages.** Public is a promise to every app. *Wins when* packages need releases of their own.
- **Other names**: Roux (crowded), Vesper (taken), Team Narcos (a joke a company would question).
