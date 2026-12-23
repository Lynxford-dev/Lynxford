# 0023. Sign-in keeps a blocked user out on every route and never tells whether an account exists

Status: Accepted

## Context

An admin must be able to stop a user at once, reversibly (deleting anonymizes, [0022](0022-identity-user-and-roles.md)).
Identity's lockout is not that: it is temporary, set by wrong passwords, and an admin "unlock" would lift a block too.

The app before Lynxford had a `BlockedAt` field checked in `CanSignInAsync` and in the security stamp check. But
`SignInAsync` — used after an email confirmation and after linking a new external login — never asks
`CanSignInAsync`, so a blocked user could get a cookie that lived until the next stamp check. And lockout counted
wrong passwords only where the page passed `lockoutOnFailure: true`.

Identity also answers `NotAllowed` (blocked, unconfirmed) or `LockedOut` before it looks at the password, and answers
an unknown name without hashing anything. Either way a stranger typing emails learns which ones have accounts: from
the message, or from how fast it came.

## Decision

```csharp
builder.Services.AddIdentity<User, IdentityRole<Guid>>().AddEntityFrameworkStores<AppDbContext>().AddLynxford<User>();
user.BlockedAt = now;   // block; null again to unblock
```

- `LynxfordUser.BlockedAt`. Set, the user is `NotAllowed` on password, two-factor and external sign-in, and gets no
  cookie from `SignInAsync` / `RefreshSignInAsync` either: the check sits in `SignInWithClaimsAsync`, where every route
  ends. The caller's redirect then lands on the sign-in page.
- Open sessions are re-checked every minute (`SecurityStampValidatorOptions.ValidationInterval`); a user blocked since,
  or whose security stamp changed, is signed out. The same check (`ValidateSecurityStampAsync`) is what an open
  Blazor Server tab asks as often: it makes no requests, so `AddLynxford` registers an `AuthenticationStateProvider` that does, unless
  the app has its own. Left to the app, it was forgotten in silence.
- A wrong password always counts towards lockout, whatever `lockoutOnFailure` the caller passes.
- **The password is checked first.** A wrong one is `Failed` whatever the account's state; only someone with the right
  password learns the account is blocked or unconfirmed — its owner, so the page may say so. Guessing a blocked
  account's password is capped by lockout like any other.
- **While locked out, every password is `Failed`, the right one too.** Otherwise the answer would tell a guesser the
  password is right and guessing would go on through the lockout. The owner sees a failure until the lockout ends, so
  the page's failure message says "or the account is locked for a few minutes". Attempts during a lockout do not
  extend it. An unknown
  name still costs one password hash, so it takes as long as a wrong password for a real account. A right password is
  hashed twice: one extra hash per successful sign-in.
- **A per-IP limit on the sign-in pages**: `LynxfordRateLimits.SignIn`, 30 requests per 15 minutes per IP by default
  (`SignInRequestsPerIp`, `SignInWindow`), 429 past it. Lockout stops guessing one account; this stops one client
  trying many accounts, or flooding sign-up and reset with letters. Two earlier apps had the same limiter word for
  word. Behind a proxy the app must set up forwarded headers, or everyone shares the proxy's IP.
- The sign-in manager is internal: apps keep injecting `SignInManager<User>`.

## Rejected

- **Block by `LockoutEnd = DateTimeOffset.MaxValue`** (Microsoft's suggestion). No new column, but an unlock after
  wrong passwords also lifts the admin's block, and the page cannot tell the two apart. *Wins when* no app needs a
  block distinct from lockout.
- **Throw from `SignInAsync` for a blocked user.** Loud, but a blocked user confirming their email is an expected case,
  not a bug: it would be an error page. *Wins when* direct sign-in is only ever called right after a check.
- **One message on the page for every failure, Identity's order kept.** No package code, but every page must remember
  it, the owner of a blocked account is never told why, and the timing still answers. *Wins when* never for a page on
  the internet.
- **Changing the security stamp on block instead of checking `BlockedAt`.** Ends sessions too, but does not stop the
  next sign-in. Both are needed; the stamp check covers sessions without a stamp change.

## Sources

- https://learn.microsoft.com/aspnet/core/security/authentication/accconfirm#disable-an-account
- https://github.com/dotnet/aspnetcore/blob/main/src/Identity/Core/src/SignInManager.cs
