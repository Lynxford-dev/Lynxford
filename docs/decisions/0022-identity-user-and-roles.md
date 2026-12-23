# 0022. Lynxford.Identity: a base user, platform roles with ids from their names

Status: Accepted. How a deletion is saved is changed by [0053](0053-deleting-a-user-is-one-save.md). "No personal data is
kept" is about the user's own rows: the journal of letters ([0041](0041-a-letter-is-saved-before-it-is-sent.md)) keeps the address up to 90 days.

## Context

Every app on Lynxford signs people in with ASP.NET Core Identity, and each one so far wrote the same parts again: a
`Guid` user with audit stamps, an `Admin` role seeded by hand, lockout, 2FA, impersonation. The two apps before
Lynxford seeded roles two ways: one wrote each role's Guid and concurrency stamp by hand, the other derived the Guid
from the name, but stored the name as its normalized name (`Admin`, not `ADMIN`), which only worked because SQL
Server's default collation ignores case.

## Decision

A new package, **Lynxford.Identity**, the server side of Identity. This record covers the user and the roles; the
sign-in parts come in later records.

```csharp
public class User : LynxfordUser { public string? FirstName { get; set; } }      // the app's user
builder.ApplyLynxfordIdentity(AppRoles.Support);                                // after base.OnModelCreating
```

- **`LynxfordUser : IdentityUser<Guid>, IEntity<Guid>, IAuditable<Guid>`.** A user cannot derive from both
  `IdentityUser` and `AuditableEntity`, so the base bridges them. It holds only what Lynxford's code reads; the app's
  fields go on its own user.
- **Deleting a user anonymizes the row.** `UserManager.DeleteAsync` (Lynxford's manager, from `AddLynxford`) sets
  name and email to `deleted-{id}@deleted.invalid`, clears password, phone and 2FA, calls the user's `Anonymize()` (the
  app overrides it for its own fields), changes the security stamp and sets `DeletedAt` in one save; then removes
  logins, roles, claims, passkeys, the authenticator key and recovery codes. Overriding `DeleteAsync` means every
  caller, Identity's own pages included, anonymizes. The row stays, so `CreatedBy` and history still point somewhere; the name is free to
  sign up with again; no personal data is kept. A reversible stop is a block, not a delete.
- **Roles are platform roles only** — who runs the system. The package has one, `LynxfordRoles.Admin`, a string
  constant like everything in Identity. An app adds its own as more strings. No `Dev`: one earlier app always checked
  it together with `Admin`, the other used it for its own developer pages — an app role. Roles inside a company (an accountant
  of company X) are not Identity roles.
- **Seeded with `HasData`**, so migrations create them. The id is the first 16 bytes of the SHA-256 of the name, the
  concurrency stamp is the id: the same in every build and every app, nothing written by hand. `NormalizedName` is
  the name in upper case, as Identity looks it up.
- **No role every user has.** Signed in is `RequireAuthenticatedUser()`; a role everyone has tells nothing apart.
- **Two-factor** (built): `LynxfordTokenProviders.EmailCode` — a 6-digit HMAC code keyed by the security stamp, alive
  10 to 15 minutes, listed only for a confirmed email (Identity would otherwise skip two-factor for a user whose only
  factor is email). Every session carries `LynxfordClaims.TwoFactor` while 2FA is on, and
  `LynxfordIdentityOptions.RolesThatNeedTwoFactor` (empty by default, a setting) leaves those roles out of a session
  without it, so `[Authorize(Roles = "Admin")]` needs nothing more. The roles stay in the database: code that asks
  `UserManager.IsInRoleAsync` sees them, so ask the session.
- **External sign-in** (built): `signIn.ExternalSignInAsync(info, newUser)` finds the account by the provider's id
  (Google's `sub`), never by email. A first sign-in uses the email only when the provider vouches for it
  (`email_verified`): no account → a new confirmed one; an unconfirmed account → taken over, its password removed (whoever
  registered it never proved the mailbox; `takenOver` lets the app correct the name they typed); a confirmed account → `SignInToLink`, the owner links from their own page.
  An enum outcome, not `Result`: the page branches on six cases, none of them a bug.
- **Impersonation and signing out everywhere** (built): `signIn.StartImpersonationAsync(admin, target)` gives the admin
  the target's session marked with `LynxfordClaims.ImpersonatorId` / `ImpersonatorName`; the mark is carried over when
  the session is rebuilt (a `PostConfigure` handler that also runs the app's own). Refused while already impersonating
  and for a blocked, deleted or `Admin` target. `StopImpersonationAsync` signs the admin back in, or only out if they
  were blocked meanwhile. `SignOutEverywhereAsync` changes the security stamp (not while impersonating: the user's own
  sessions are theirs). Who may impersonate, and the log, are the app's.
- **Not built yet:** `IAccountEmails<TUser>` waits for package code that sends a letter: today the pages send them, and
  their texts are the app's. The Blazor side (revalidating open tabs with `ValidateSecurityStampAsync`, the current user
  from `AuthenticationStateProvider`) goes to Lynxford.Blazor. The `dotnet new` template with the pages comes after all
  packages.

## Rejected

- **Hand-written role Guids.** Every new role needs an invented Guid, and nothing checks it. *Wins when* a role must
  keep an id an existing database already has (adopting Lynxford: then write that migration by hand).
- **Seeding at startup through `RoleManager`.** No ids at all, but it runs on every start, races between instances and
  is invisible in migrations. *Wins when* roles are created by admins at run time.
- **Roles as an enum.** Cannot be extended from another assembly. *Wins when* never: Identity speaks strings.
- **A base user that is `ISoftDelete`.** The deleted user keeps their unique name, and their external login's key
  (`LoginProvider`, `ProviderKey`) stays taken, so signing up again fails on the database; the query filter hides the
  user from Identity's own lookups; all personal data is kept. *Wins when* a deleted user must be restorable with
  everything they had.
- **A `User` role for everyone.** Without permissions on roles it is the same as signed in. Templates that seed one
  (`Basic`, ABP's `IsDefault`) hang the ordinary user's permissions on it. *Wins when* roles carry permissions — then
  any app role gets a "give to new users" flag, not a base `User` role. Kinds of users (staff, clients) are app roles.

## Sources

- https://learn.microsoft.com/aspnet/core/security/authentication/customize-identity-model
- https://learn.microsoft.com/ef/core/modeling/data-seeding
