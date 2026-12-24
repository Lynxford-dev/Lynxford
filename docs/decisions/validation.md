# Validation checks the request, then the data, and tells all broken rules at once

## Decision

Two kinds of rules, both FluentValidation, both nested in the operation and run by the [pipeline](pipeline.md):

- **The validator** looks at the request alone: required fields, formats, "a director unless sole trader". No dependencies, no queries.
- **The data rules** (`DataRules<T>`) look at stored data: a taken code, a colleague of another company. They run only when the
  validator passed, so a malformed request costs no query, and take the operation's context. Each check is a method of the feature's own
  class that returns a `Failure` or null: `Check((r, ct) => checks.CodeIsFreeAsync(r.Code, ct))`.

The handler has no checks left. The unique index still guards the race between a rule and the save ([failures](failures.md)).

- **Every operation with something to check has rules, whatever its name.** What counts is `IOperation` with a text, a number, a date, a
  list or a class in it. Ids, flags, enums and bytes ask for nothing. `EveryRequestHasAValidator` once looked for names ending in
  `Request` and saw none in an app with a hundred operations. One with nothing to check is named in the call.
- **A read need not have a validator; when it has one, it runs.**
- **A [form](forms.md) uses the same validator while the user types**, without the data rules.

## Rejected

- **Plain `if`s in the method.** The first version: only the first error is told, and they fill the handler. *Wins when* there is no pipeline.
- **Loading the data first and passing it to the validator.** Queries even for an empty name. *Wins when* most failures are database rules.
- **`MustAsync` in the validator.** Create and update each write the query again. *Wins when* one operation has one such rule.
- **One `CustomAsync` for all the checks.** Mixes queries with plumbing. *Wins when* the number of queries is measurable; `Add` is there for it.
- **Data rules before the scope step.** A stranger would learn which codes exist in another company.
- **Data annotations, or a language of rules of our own.** *Wins when* the rules are flat.
- **An empty validator for every operation.** Half of them carry only ids.

## Worth knowing

- All failures of the data rules are reported as `Validation`; a check's own kind and code are not kept.
- A data rule names the property by its whole path (`Input.Title`), or the error lands at the bottom of the form.

Source: [FluentValidation](https://docs.fluentvalidation.net/en/latest/async.html).
