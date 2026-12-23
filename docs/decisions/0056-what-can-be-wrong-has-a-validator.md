# 0056. An operation with something to check has a validator, whatever its name

Status: Accepted. Changes the check of [0005](0005-conventions-are-tests-not-interfaces.md).

## Context

`EveryRequestHasAValidator` looked at types named `…Request`. Operations are named by what they do (`SaveCatalogRule`), so in an app
with over a hundred of them the test saw none and passed.

## Decision

- Every `IOperation` with a text, a number, a date, a list or a class in it has a validator or data rules.
- Ids, flags, enums and bytes ask for nothing: the page sends them, and the handler looks the id up anyway.
- What counts is the interface it implements; the name counts for nothing. A read (`IReadOperation`) is not checked.
- One with nothing to check all the same (a token the handler looks up) is named in the call.

## Rejected

- **A validator for every operation.** Half of them carry only ids: an empty validator each, or a long list of exceptions.

## Consequences

- Tried on that app: 9 operations are named, each to be given a validator or put on the list.
