# The packages speak English; an app brings its own words

Two apps speak Ukrainian, and what the packages say to a user (a taken value, a lost edit, the buttons of a dialog) was English. Only the
components' texts could be replaced; for a failure each app had a pipeline step that swapped the message by its code.

## Decision

- **An app gives one file of texts for all the packages**, `LynxfordTexts.Use(...)` at startup, with only the keys it wants to change.
- **A text is looked for in three places**: what `AddLynxfordBlazor(t => ...)` set, the app's file, the package's English. A missing key is not
  an error. A wrong file name is, at startup.
- **A key is a name**, never the English text: correcting a sentence of ours must not cut off a translation. A failure with a code has the code
  as its key; the others have a key of their own.
- **`LynxfordTexts` is static**, like FluentValidation's `ValidatorOptions.Global`: `SaveAsync` has no services to ask.
- **A text is read at every use**, never kept in a static field: that would keep the language of the first user.
- **A convention finds what is not translated**, `TextsAreTranslated`. An app that changes two words does not call it.

## Rejected

- **`IStringLocalizer<T>`.** Looks in the assembly of `T`, so it never finds the app's file, and needs the container. *Wins when* the texts are the app's own.
- **Ukrainian inside the packages.** Every language would be ours to keep. *Wins when* many apps copy the same file.
- **A package of translations.** It would depend on all the others, and an app would get packages it does not use.

## Worth knowing

- Without the convention a misspelt key, or a text new in an update, is silently English.
- The convention reads the app's main file, not `LynxfordStrings.uk.resx` beside it.
- FluentValidation's built-in messages are not in the file: they follow `CurrentUICulture` by themselves.
- `LynxTexts.Culture` is the format of dates and numbers, not the language of the texts.

Source: [resources in .NET](https://learn.microsoft.com/dotnet/core/extensions/resources).
