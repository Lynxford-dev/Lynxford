# Why things are the way they are

One page for each subject. It says what holds **today**, what was rejected, **and when the rejected option would win**, so that a decision is
revisited on evidence, not taste.

- **A page is changed in place**, in the commit that changes the code. What it said before is in git.
- **A new page only for a new subject.** A detail goes into the page of its subject.
- How to use a thing is in the [guide](../guide.md), not here.

| Page | Decided |
|---|---|
| [failures](failures.md) | Expected failures are a `Result`; only two failures of a save are expected |
| [pipeline](pipeline.md) | Every user action goes through one pipeline, in a scope and with a context of its own |
| [validation](validation.md) | The request is checked, then the data; all broken rules at once |
| [rules-and-tests](rules-and-tests.md) | What a machine can check fails the build or a test; data tests run on SQL Server |
| [data-access](data-access.md) | EF Core without repositories; entities, projections, row versions |
| [domain-events](domain-events.md) | An entity raises events, the save dispatches them |
| [encryption](encryption.md) | Encrypted columns, keys by version, a guard on queries |
| [packages](packages.md) | How the packages are split, named and versioned |
| [settings](settings.md) | Settings are found by themselves and checked at startup |
| [texts](texts.md) | The packages speak English; an app brings its own words |
| [cache](cache.md) | Nothing is cached unless the read says so |
| [timings](timings.md) | Timings stay in the app's database, logs leave it |
| [identity](identity.md) | Users, roles, signing in, deleting, impersonation |
| [email](email.md) | Letters, their journal, background jobs |
| [notifications](notifications.md) | A notice is a row for each person; live pages are told only to look again |
| [forms](forms.md) | A form sends an operation; what a field is |
| [pages](pages.md) | Loading, errors, dialogs |
| [navigation](navigation.md) | The menu of a site; folding it is the browser's work |
| [charts](charts.md) | Five kinds of our own, drawn by the server; a gap is not a zero |
| [lists](lists.md) | The table, the board, the scheduler |
| [styles](styles.md) | One stylesheet; a theme is a record |

Until 2026-12-24 these were 49 numbered records (`ADR 0014`); a number in an old commit is found with `git log -- docs/decisions/0014*`.
