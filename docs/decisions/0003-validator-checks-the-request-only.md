# 0003. A validator checks the request only; database checks are plain `if`s

Status: Superseded by [0015](0015-validator-checks-the-request-then-the-data.md)

## Context

A write operation checks two kinds of things. Rules about the request itself: required fields, lengths, formats, "a
director is required unless the client is a sole trader". And rules that need the database: a code already in use, a
colleague who belongs to another company, a parent that does not exist. Hand-written `if … return` chains stop at the
first error, so a form shows problems one at a time, and create and update tend to copy the same checks.

## Decision

1. **One request type per write operation**, instead of a long parameter list.
2. **One FluentValidation validator per request**, checking only the request. It returns every broken field at once and
   runs before any query. Rules shared by create and update live in one validator both include.
3. **Database checks are plain `if`s after the validator**, each a named method shared by the operations that need it,
   stopping at the first failure. Only what the request actually names is queried.
4. A value already taken comes back as a validation error on its field; the unique index still guards the race. Losing
   that race is rare and comes back from `SaveAsync` as a `Conflict` (`Lynxford.Duplicate`) without a field.

```csharp
if (CreateValidator.Validate(request).ToFailure() is { } invalid) return invalid;
if (await CheckLinksAsync(db, access, request, existing: null, ct) is { } badLink) return badLink;
```

## Rejected

- **Load everything first into a context, then one validator over request and context.** Tried: it queried the
  database even for a request with a blank name, and link rules read worse than `if`s. *Wins when* most failures users
  actually hit are database rules, not field rules.
- **Two validators (fields, then links over a loaded object).** Tried: every link error had to be re-pointed at a
  request field (`OverridePropertyName` eight times in one class).
- **Data annotations plus a small helper** (the guide's default). *Wins when* rules are flat; they cannot express
  "required when the org form is X" or per-item errors in a list without growing into a library.
- **A validation DSL of our own.** It would grow into a smaller FluentValidation that only we know.

## Consequences

- Link errors arrive one at a time. Users rarely see them — pickers only offer valid choices — so they are defence
  against calls from imports, jobs and tests, where "first error, stop" is enough.
- `ToFailure()` in Lynxford.Core is the only glue Lynxford needs ([0010](0010-packages-split-by-dependency.md)).

## Sources

- Blazor Server Engineering Guide, ch09 step 2 ("a malformed request should not cost a database connection"), ch14.
- https://docs.fluentvalidation.net/
