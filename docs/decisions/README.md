# Decision records

One file per decision that shapes how code built on Lynxford is written. Each record says what was decided, what was
rejected, **and when the rejected option would win** — so a decision can be revisited on evidence, not taste.

Format (Michael Nygard's ADR): Context · Decision · Rejected · Consequences · Sources. Status is `Accepted`,
`Superseded by NNNN` or `Rejected`. Once a version with it is published, a record is never edited to say
something else: a new one supersedes it, and only the status line of the old one points there. Until then it may still change.

| # | Decision | Status |
|---|---|---|
| [0001](0001-expected-failures-are-results.md) | Expected failures are a `Result`, not exceptions | Accepted |
| [0002](0002-no-mediator.md) | No mediator: a service method is the use case | Superseded by 0014 |
| [0003](0003-validator-checks-the-request-only.md) | A validator checks the request only; database checks are plain `if`s | Superseded by 0015 |
| [0004](0004-dtos-own-their-mapping.md) | A request maps itself into an entity; a DTO projects itself from one | Accepted |
| [0005](0005-conventions-are-tests-not-interfaces.md) | Conventions are checked by tests, not marker interfaces | Accepted; the validator check changed by 0056 |
| [0006](0006-rules-come-from-microsoft.md) | The rules come from Microsoft's analyzers and docs, and fail the build | Accepted |
| [0007](0007-no-repository.md) | No repository or unit of work over EF Core | Accepted; one context per operation since 0052 |
| [0008](0008-only-two-save-failures-are-expected.md) | Only two save failures are expected: concurrency and a taken unique value | Accepted |
| [0009](0009-no-change-log.md) | No change log in Lynxford; history comes from the database when needed | Accepted |
| [0010](0010-packages-split-by-dependency.md) | Packages are split by what they make you depend on and where they go | Accepted |
| [0011](0011-encrypted-columns.md) | Encrypted columns: AES-GCM in a value converter, keys by version, a guard on queries | Accepted |
| [0012](0012-entity-configuration-in-its-own-file.md) | Each entity is configured in its own file, never in `OnModelCreating` | Accepted; its check superseded by 0013 |
| [0013](0013-entity-configuration-checked-by-banned-api.md) | Configuring an entity in `OnModelCreating` is a banned API, not an IL-reading test | Accepted |
| [0014](0014-operations-go-through-one-pipeline.md) | Every user action goes through one pipeline (source-generated mediator) | Accepted; the scope it runs in changed by 0024 |
| [0015](0015-validator-checks-the-request-then-the-data.md) | Validation checks the request, then the data — all broken rules at once | Accepted; the check in a form changed by 0025 |
| [0016](0016-domain-events-dispatched-on-save.md) | An entity raises domain events; the save dispatches them | Accepted |
| [0017](0017-queries-live-next-to-the-entity.md) | Repeated queries live next to the entity; a handler loads its data itself | Accepted; whose context changed by 0052 |
| [0018](0018-entities-have-a-key-and-a-base.md) | An entity has a key Lynxford knows, and two small bases to derive from | Accepted |
| [0019](0019-the-name-is-lynxford.md) | The libraries are named Lynxford | Accepted |
| [0020](0020-data-tests-run-on-sql-server.md) | Data tests run on SQL Server in Docker, not SQLite | Accepted |
| [0021](0021-row-version-is-an-interface.md) | A row version is an interface the entity opts into, checked with `ExpectVersion` | Accepted |
| [0022](0022-identity-user-and-roles.md) | Lynxford.Identity: a base user, platform roles with ids from their names | Accepted; how a deletion is saved changed by 0053 |
| [0023](0023-sign-in-keeps-blocked-users-out.md) | Sign-in keeps a blocked user out on every route and never tells whether an account exists | Accepted |
| [0024](0024-every-operation-has-its-own-scope.md) | Every operation runs in its own DI scope, not the circuit's | Accepted |
| [0025](0025-a-form-sends-an-operation.md) | A form sends an operation and shows its errors under the fields | Accepted |
| [0026](0026-one-plain-stylesheet.md) | Components are styled by one plain stylesheet, one class per rule | Accepted |
| [0027](0027-fields-are-native-inputs.md) | A field is the browser's own input in one common frame | Accepted; `disabled` changed by 0055 |
| [0028](0028-overlays-in-one-host.md) | Dialogs, popups and toasts are drawn in one host | Accepted |
| [0029](0029-a-page-loads-in-parts.md) | A page loads in parts, and an exception stops at the page's edge | Accepted |
| [0030](0030-own-table-in-markup.md) | A table asks an operation for its rows | Accepted |
| [0031](0031-a-date-is-typed-as-text.md) | A date is typed as text and picked from our own calendar | Accepted |
| [0032](0032-a-theme-is-a-record-of-colours.md) | A theme is a record of colours | Accepted |
| [0033](0033-own-scheduler.md) | A scheduler of our own, drawn as a table | Accepted |
| [0040](0040-a-letter-is-a-razor-component.md) | A letter is a .razor with samples | Accepted |
| [0041](0041-a-letter-is-saved-before-it-is-sent.md) | A letter is saved first, then sent; the journal is that table | Accepted |
| [0042](0042-background-jobs-are-plain-hangfire.md) | Background jobs are plain Hangfire, and what goes into them | Accepted |
| [0043](0043-the-mail-service-is-an-interface.md) | The mail service is an interface the app implements | Accepted |
| [0044](0044-mail-pages-are-a-separate-package.md) | The mail pages are a separate package, and a letter lives in an iframe | Accepted |
| [0050](0050-timings-are-kept-logs-leave.md) | Timings are kept in the app's database as totals; logs leave the app | Accepted |
| [0051](0051-a-read-says-it-is-cached.md) | Nothing is cached unless the read operation says so | Accepted |
| [0052](0052-an-operation-has-one-context.md) | An operation has one context, shared by its steps | Accepted |
| [0053](0053-deleting-a-user-is-one-save.md) | Deleting a user is one save | Accepted |
| [0054](0054-settings-are-found-and-checked-at-startup.md) | Settings are found by themselves and checked at startup | Accepted |
| [0055](0055-disabled-is-a-parameter.md) | What a component reads is a parameter, not an HTML attribute | Accepted |
| [0056](0056-what-can-be-wrong-has-a-validator.md) | An operation with something to check has a validator, whatever its name | Accepted |
