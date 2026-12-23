# 0015. Validation checks the request, then the data — all broken rules at once

Status: Accepted. Supersedes [0003](0003-validator-checks-the-request-only.md). How a form checks what is typed is changed
by [0025](0025-a-form-sends-an-operation.md).

## Context

[0003](0003-validator-checks-the-request-only.md) kept database checks as `if`s after the validator, because a
validator that queries would run before the access check and needs the caller's role. Tried in the app built before
Lynxford, the plain `if`s grew in every write method, and a rule that needed stored data (the org form of the client being
edited) had to be loaded first and passed into the validator — more lines, not fewer. With the pipeline
([0014](0014-operations-go-through-one-pipeline.md)) both reasons are gone: the scope step runs before validation and
keeps the caller for the call.

## Decision

Two kinds of validator per write operation, both FluentValidation, both run by the pipeline:

- **The validator** — the request on its own: required fields, formats, "a director unless sole trader". No
  dependencies, no queries.
- **The data rules** (`DataRules<T> : AbstractValidator<T>`) — rules against stored data: a taken code, a colleague
  from another company, a parent the caller may not see. Every check runs, so every broken rule comes back at once. The
  caller comes from the scope step.

```csharp
internal sealed class DataRules : DataRules<CreateClientRequest>
{
    public DataRules(ClientChecks checks)
    {
        Check((r, ct) => checks.CodeIsFreeAsync(r.Code, ct));       // a Failure that says what is wrong, or null
        Check((r, ct) => checks.CanBeMainAsync(r.ParentClientId, ct));
    }
}
```

`Check` was added when a real app moved onto the pipeline: the first form of this record, one `CustomAsync` that opens
one context and runs every check in it, mixed the queries with the plumbing, and the same checks were needed by create
and update. Now a check is a method of the feature's own class (`ClientChecks`), which decides whether its checks share a
context. All failures are reported as `Validation`: a check's kind and code are not kept.

The pipeline runs the data rules only once every request-only validator passed — the behaviour orders them, not the
registration — so a malformed request costs no query. The handler has no checks left.

The unique index still guards the race between the rule and the save; losing it comes back from `SaveAsync` as a
`Conflict` without a field ([0008](0008-only-two-save-failures-are-expected.md)).

A form validates as the user types with the same request-only validator (MudBlazor: `Validation="@Validator.ValidateValue(command)"`);
the data rules run only in the pipeline.

## Rejected

- **Plain `if`s in the method** ([0003](0003-validator-checks-the-request-only.md)). First error only, and they fill
  the handler. *Wins when* there is no pipeline.
- **Loading the data first and passing it to the validator.** Every value the rules need becomes a query line in the
  caller and a constructor parameter in the validator.
- **`MustAsync` per rule.** The query sits inside the validator, so create and update each write it again.
  *Wins when* an operation has a single data rule nobody else needs.
- **One `CustomAsync` with one context for all checks.** One connection instead of a few. *Wins when* an operation has so
  many checks that opening a context for each is measurable; `Add` is there for it.
- **Data rules before the scope check.** A non-member would learn which codes exist in another company.

## Consequences

- Data rules are scoped (they take a context factory); request validators stay singletons.
- Their tests need a database (SQLite in memory), the request validators' do not.
- Errors from the data rules arrive in the order the checks run, not in the order of the form's fields.

## Sources

- https://docs.fluentvalidation.net/en/latest/async.html
- Blazor Server Engineering Guide, ch09 step 2 ("a malformed request should not cost a database connection").
