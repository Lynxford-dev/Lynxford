using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Lynxford.Identity;

// Identity's sign-in with Lynxford's rules: a blocked user gets no session on any route, a wrong password always counts
// towards lockout, a password sign-in never tells a stranger whether the account exists, and a session carries the
// two-factor claim and only the roles it may have.
internal sealed class LynxfordSignInManager<TUser>(
    UserManager<TUser> users,
    IHttpContextAccessor contextAccessor,
    IUserClaimsPrincipalFactory<TUser> claimsFactory,
    IOptions<IdentityOptions> optionsAccessor,
    ILogger<SignInManager<TUser>> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<TUser> confirmation,
    IOptions<LynxfordIdentityOptions> lynxford)
    : SignInManager<TUser>(users, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
    where TUser : LynxfordUser
{
    private static string? unknownUserHash;

    // Every session is built here: at sign-in, on refresh, and by the periodic security stamp check.
    public override async Task<ClaimsPrincipal> CreateUserPrincipalAsync(TUser user)
    {
        var principal = await base.CreateUserPrincipalAsync(user);
        var identity = (ClaimsIdentity)principal.Identity!;
        if (user.TwoFactorEnabled)
            identity.AddClaim(new Claim(LynxfordClaims.TwoFactor, "true"));
        else
            foreach (var role in identity.FindAll(identity.RoleClaimType)
                         .Where(c => lynxford.Value.RolesThatNeedTwoFactor.Contains(c.Value)).ToList())
                identity.RemoveClaim(role);
        return principal;
    }

    // Password, two-factor and external sign-in ask this first: a blocked user is NotAllowed.
    public override async Task<bool> CanSignInAsync(TUser user) =>
        user.BlockedAt is null && await base.CanSignInAsync(user);

    // Hashes the password even for an unknown name, so the answer takes as long as for a real account.
    public override async Task<SignInResult> PasswordSignInAsync(
        string userName, string password, bool isPersistent, bool lockoutOnFailure)
    {
        if (await UserManager.FindByNameAsync(userName) is { } user)
            return await PasswordSignInAsync(user, password, isPersistent, lockoutOnFailure);

        // The default hasher never reads the user.
        var hasher = UserManager.PasswordHasher;
        hasher.VerifyHashedPassword(null!, unknownUserHash ??= hasher.HashPassword(null!, ""), password);
        return SignInResult.Failed;
    }

    // Identity answers NotAllowed or LockedOut before it looks at the password: an answer about the account to anyone
    // who types its name. Here a wrong password is Failed whatever the account's state, and always counts towards
    // lockout (a caller passing lockoutOnFailure: false would let a password be guessed forever).
    // While locked out, the right password is Failed too: a different answer would let guessing go on through the
    // lockout. The hash still runs, so the answer takes as long.
    // ponytail: a right password is hashed twice (here and in base): one extra hash per successful sign-in.
    public override async Task<SignInResult> CheckPasswordSignInAsync(TUser user, string password, bool lockoutOnFailure)
    {
        var right = await UserManager.CheckPasswordAsync(user, password);
        if (await UserManager.IsLockedOutAsync(user))
            return SignInResult.Failed;
        if (right)
            return await base.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);

        await UserManager.AccessFailedAsync(user);
        return SignInResult.Failed;
    }

    // Every route ends here, including SignInAsync after an email confirmation or a new external login, which never ask
    // CanSignInAsync: no cookie for a blocked user. The caller's redirect then lands on the sign-in page.
    public override Task SignInWithClaimsAsync(
        TUser user, AuthenticationProperties? authenticationProperties, IEnumerable<Claim> additionalClaims) =>
        user.BlockedAt is null
            ? base.SignInWithClaimsAsync(user, authenticationProperties, additionalClaims)
            : Task.CompletedTask;

    // Open sessions are re-checked every ValidationInterval: a user blocked since is signed out.
    public override async Task<TUser?> ValidateSecurityStampAsync(ClaimsPrincipal? principal) =>
        await base.ValidateSecurityStampAsync(principal) is { BlockedAt: null } user ? user : null;
}
