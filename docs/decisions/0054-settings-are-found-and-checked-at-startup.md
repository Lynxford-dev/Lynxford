# 0054. Settings are found by themselves and checked at startup

Status: Accepted

## Context

Every settings class cost two lines in a central list, and nothing checked the values. .NET's binder ignores the word
`required`: a missing address became null and broke the first letter that needed it, days after the release.

## Decision

```csharp
public interface ITaxSettings { string Address { get; }  int BatchSize { get; } }

public sealed class TaxSettings : ISettings, ITaxSettings
{
    public static string Section => "Tax";
    public required string Address { get; init; }
    [Range(1, 100)] public int BatchSize { get; init; } = 15;
}

internal sealed class TaxSync(ITaxSettings settings)
```

- **`InstallServices` finds every `ISettings` class**, as it finds the installers, and registers it by its own interface.
- **The code depends on the interface** (dependency inversion): a test gives any values, crooked ones too. A settings class
  without an interface is refused.
- **`required` means required.** When the app starts, a missing `required` value, a value of the wrong type or a broken
  `[Range]` stops it, before background services and the first request. All problems are listed at once, with the names of
  the settings and never their values, which may be secrets.
- **The section is written out**, like `Permission` on an operation: renaming the class does not cut it off from its settings.
- **`ISettings` is in Lynxford.Core**, which it costs nothing. Finding and checking are in Lynxford.Operations, beside
  `IServiceInstaller`: they need the configuration packages.
- **A Lynxford package declares an interface with what it needs, and the app's settings class implements it.** The app decides
  where the values come from.

## Rejected

- **`IOptions<T>` in the code.** A wrapper in every constructor and `Options.Create(…)` in every test. *Wins when* a value has to
  change without a restart (`IOptionsMonitor<T>`).
- **The section named after the class.** One line less, but a rename silently reads nothing.
- **A `partial` settings class, half in the package.** The parts of a class have to be in one project.
- **Everything in Lynxford.Core.** Each project with a `Result` would get the configuration packages
  ([0010](0010-packages-split-by-dependency.md)).

## Consequences

- A changed setting needs a restart.
- The values are read at the first use, not at registration, so a test host may add its configuration later.
- A list with a default value is added to by the configuration, not replaced: that is how .NET's binder works.
- An app without a generic host gets the same errors, but at the first use.

## Sources

- https://learn.microsoft.com/dotnet/core/extensions/options
- https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/architectural-principles#dependency-inversion
