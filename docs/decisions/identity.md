# Lynxford.Identity: one base user, and nobody else's key opens an account

Every app wrote the same parts around ASP.NET Core Identity again: a user with audit stamps, an `Admin` role, lockout, two-factor, impersonation.

## Decision: users and roles

- **`LynxfordUser`** is an `IdentityUser<Guid>` with audit stamps. The app's fields go on its own user.
- **Deleting anonymizes the row**, so history still points somewhere: the name becomes `deleted-{id}@deleted.invalid`, every way in goes, and the name
  and the Google account are free again. `DeleteAsync` is overridden, so Identity's own pages do the same. To stop somebody for a while, block them.
- **`Anonymize()` is abstract**: an app that forgot it would keep the name of a deleted user.
- **It is one save**, together with what the app changed in the same context. All of it happens or nothing does; after a failure nothing is left for
  the next save to finish.
- **Only platform roles**, seeded by a migration, with an id made from the name (SHA-256): the same in every build. The package has `Admin`; the app
  adds its own. A role inside a company is not an Identity role. There is no role that everybody has.

## Decision: signing in

- **`BlockedAt` keeps a user out on every route**, a direct `SignInAsync` too: the check is where all routes end.
- **Open sessions are checked every minute.** A Blazor Server tab makes no requests, so `AddLynxford` checks tabs itself. A database that is away
  says nothing about the user: the tab stays and is asked about again.
- **Nobody learns whether an account exists.** The password is checked first; a wrong one is `Failed` whatever the account's state. An unknown name
  and an account without a password cost one hash as well. Only the right password shows "blocked" or "unconfirmed".
- **While locked out, every password is `Failed`**, the right one too, or guessing would go on through the lockout. A wrong password always counts, and
  so does a wrong emailed code.
- **30 requests in 15 minutes per IP** on the sign-in pages (`LynxfordRateLimits.SignIn`); an IPv6 client is counted by its /64.
- **Two-factor by an emailed code** of 6 digits, alive 10 to 15 minutes. `RolesThatNeedTwoFactor` leaves such a role and its claims out of a session
  without it.
- **`SkipTwoFactor` turns the second step off for the whole app**: on a developer's machine, or where nobody wants it. Such roles count then, and the
  session says two-factor is on, so no policy of the app needs a second version. It works in every environment, Production too: which app needs
  two-factor is the app's choice. A user who has it on is not asked either.
- **An external login finds the account by the provider's id**, never by email. The email counts only for the first time and only when the provider
  vouches for it: no account → a new one; a confirmed one → the owner links it from their own page; **an unconfirmed one → taken over, after its
  password, logins, passkeys, second factor and phone are gone**. Whoever registered it never proved the mailbox.
- **A role taken away ends the sessions** that have it.
- **Impersonation** marks the session with the admin behind it, and ends when the admin is blocked, deleted or signed out everywhere. Not of
  another admin, not twice. Who may do it, and the log, are the app's.

## Rejected

- **Role ids written by hand.** *Wins when* the database already has them. **Seeding at startup**: *wins when* admins create roles at run time.
- **Roles as an enum.** Identity speaks strings.
- **A soft-deleted user.** Keeps the unique name and the personal data. *Wins when* a deleted user must come back with everything.
- **A `User` role for everyone.** *Wins when* roles carry permissions.
- **Blocking by an endless lockout** (Microsoft's suggestion). Unlocking after wrong passwords would lift the block too.
- **Blocking by a new security stamp.** Ends sessions, but does not stop the next sign-in.
- **Throwing for a blocked user.** Confirming an email while blocked is not a bug.
- **Deleting in a transaction around many saves.** *Wins when* a step needs a value the database makes.
- **Refusing a first external login when a stranger registered the address.** The real owner would be locked out by anybody who knows it.

## Worth knowing

- Asking `UserManager.IsInRoleAsync` sees a role that the session does not have for want of two-factor: ask the session.
- The deletion reaches two members of Identity's store by reflection ([backlog](../backlog.md)).
- The journal of [letters](email.md) keeps an address until the letter is deleted by age.
- Behind a proxy the app sets up forwarded headers, or everybody shares one IP.
- Letters about accounts are sent by the app's pages, with its texts.

Sources: [customizing Identity](https://learn.microsoft.com/aspnet/core/security/authentication/customize-identity-model),
[SignInManager](https://github.com/dotnet/aspnetcore/blob/main/src/Identity/Core/src/SignInManager.cs),
[AutoSaveChanges](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.entityframeworkcore.userstore-10.autosavechanges).
