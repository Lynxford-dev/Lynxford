# Settings are found by themselves and checked at startup

.NET's binder ignores `required`: a missing address became null and broke the first letter that needed it, days after the release.

## Decision

- **`InstallServices` finds every `ISettings` class** and registers it by its own interface. The code depends on the interface, so a test gives any values.
- **`required` means required.** A missing value, a wrong type or a broken `[Range]` stops the start. All problems are listed at once, by name and never with
  the value, which may be a secret.
- **The section is written out** (`Section => "Tax"`): renaming the class does not cut it off.
- **A Lynxford package declares an interface with what it needs**, and the app's settings class implements it.
- `ISettings` is in Lynxford.Core; the finding is in Lynxford.Operations, which has the configuration packages.

## Rejected

- **`IOptions<T>`.** A wrapper in every constructor. *Wins when* a value has to change without a restart.
- **A section named after the class.** A rename silently reads nothing.

## Worth knowing

- A list with a default is added to by the configuration, not replaced: that is how .NET's binder works.
- An app without a generic host gets the same errors at the first use.

Source: [options](https://learn.microsoft.com/dotnet/core/extensions/options).
