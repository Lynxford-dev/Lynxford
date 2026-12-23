# 0053. Deleting a user is one save

Status: Accepted. Changes in [0022](0022-identity-user-and-roles.md) how the deletion is saved.

## Context

`UserManager.DeleteAsync` anonymized the row in one save, then removed logins, roles, claims, passkeys and two-factor, each in
its own. A failure in between left a deleted user whose Google account stayed taken. An app also deletes things Identity does
not know, such as memberships, and those have to go together with the user.

## Decision

`DeleteAsync` switches the store's `AutoSaveChanges` off for its length and saves once at the end. All of it happens or nothing
does. The store uses the scope's context, so changes the app made there before the call are part of the same save:

```csharp
db.Memberships.RemoveRange(memberships);
var deleted = await users.DeleteAsync(user);   // the user and the memberships, together
```

## Rejected

- **A transaction around the separate saves.** Works, but needs the provider's retry strategy around it, and runs save
  interceptors and domain events many times. *Wins when* a step needs a value the database makes.
- **A `DbContext` extension without `UserManager`.** Identity's own pages would go on using the old way.

## Consequences

- `AutoSaveChanges` and `Context` are reached by reflection: the EF store is generic over nine of the app's types. A store that is not
  EF's keeps saving step by step.
- After a failure the user and what hangs off them are put back in the context, so a later save there does not finish the deletion.
  The app's own changes stay in it.

## Sources

- https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.entityframeworkcore.userstore-10.autosavechanges
