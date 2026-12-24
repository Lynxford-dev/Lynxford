using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace Lynxford.Identity;

/// <summary>
/// An admin working as another user, and signing out of every session. Call these from a plain HTTP endpoint: only a
/// request can rewrite the cookie. Who may impersonate whom, and the log of it, are the app's.
/// </summary>
public static class ImpersonationExtensions
{
    /// <summary>
    /// Replaces the admin's session with <paramref name="target"/>'s, marked with
    /// <see cref="LynxfordClaims.ImpersonatorId"/> and <see cref="LynxfordClaims.ImpersonatorName"/>; the mark survives the
    /// periodic session rebuild. The session ends when the admin is blocked, deleted or signed out everywhere. Refused while already impersonating, and for a target who is blocked, deleted or an
    /// <see cref="LynxfordRoles.Admin"/> (working as another admin would be a way to their powers). The session is not
    /// persistent: closing the browser ends it.
    /// </summary>
    /// <param name="signIn">The sign-in manager.</param>
    /// <param name="admin">Who starts.</param>
    /// <param name="target">Whose session to start.</param>
    /// <param name="adminName">The admin's name for a banner; the user name when left out.</param>
    public static async Task<Result> StartImpersonationAsync<TUser>(
        this SignInManager<TUser> signIn, TUser admin, TUser target, string? adminName = null)
        where TUser : LynxfordUser
    {
        ArgumentNullException.ThrowIfNull(signIn);
        ArgumentNullException.ThrowIfNull(admin);
        ArgumentNullException.ThrowIfNull(target);

        if (signIn.Context.User.ImpersonatorId() is not null)
            return Failure.Business(Texts.Say("Lynxford.Identity.AlreadyImpersonating"));
        if (target.BlockedAt is not null || target.DeletedAt is not null)
            return Failure.Forbidden(Texts.Say("Lynxford.Identity.UserIsGone"));
        if (await signIn.UserManager.IsInRoleAsync(target, LynxfordRoles.Admin))
            return Failure.Forbidden(Texts.Say("Lynxford.Identity.UserIsAdmin"));

        var principal = await signIn.CreateUserPrincipalAsync(target);
        var identity = (ClaimsIdentity)principal.Identity!;
        identity.AddClaim(new Claim(LynxfordClaims.ImpersonatorId, admin.Id.ToString()));
        identity.AddClaim(new Claim(LynxfordClaims.ImpersonatorName, adminName ?? admin.UserName ?? ""));
        identity.AddClaim(new Claim(LynxfordClaims.ImpersonatorStamp, admin.SecurityStamp ?? ""));
        await signIn.Context.SignInAsync(
            IdentityConstants.ApplicationScheme, principal, new AuthenticationProperties { IsPersistent = false });
        return Result.Ok();
    }

    /// <summary>
    /// Ends impersonation: the admin is signed back in as themselves, or, if they are blocked, deleted or signed out
    /// everywhere by now, simply signed out. Returns whether the admin is back in; false also when the session was not an impersonation.
    /// </summary>
    public static async Task<bool> StopImpersonationAsync<TUser>(this SignInManager<TUser> signIn) where TUser : LynxfordUser
    {
        ArgumentNullException.ThrowIfNull(signIn);
        if (signIn.Context.User.ImpersonatorId() is null)
            return false;

        await signIn.SignOutAsync();
        if (await signIn.UserManager.FindImpersonatorAsync(signIn.Context.User) is not { } admin)
            return false;
        await signIn.SignInAsync(admin, isPersistent: false);
        return true;
    }

    /// <summary>
    /// Ends every session of the signed-in user, this one included: a new security stamp fails the others at their next
    /// check, within a minute. While impersonating, only this session ends: the user's own sessions are theirs.
    /// </summary>
    public static async Task SignOutEverywhereAsync<TUser>(this SignInManager<TUser> signIn) where TUser : LynxfordUser
    {
        ArgumentNullException.ThrowIfNull(signIn);
        if (signIn.Context.User.ImpersonatorId() is null && await signIn.UserManager.GetUserAsync(signIn.Context.User) is { } user)
            await signIn.UserManager.UpdateSecurityStampAsync(user);
        await signIn.SignOutAsync();
    }

    /// <summary>The id of the admin working as this user, or null in the user's own session.</summary>
    public static Guid? ImpersonatorId(this ClaimsPrincipal user) =>
        Guid.TryParse(user?.FindFirstValue(LynxfordClaims.ImpersonatorId), CultureInfo.InvariantCulture, out var id) ? id : null;

    // The admin behind the session, or null when their own session would be over by now.
    internal static async Task<TUser?> FindImpersonatorAsync<TUser>(this UserManager<TUser> users, ClaimsPrincipal session)
        where TUser : LynxfordUser =>
        session.ImpersonatorId() is { } id
        && await users.FindByIdAsync(id.ToString()) is { BlockedAt: null, DeletedAt: null } admin
        && session.HasClaim(LynxfordClaims.ImpersonatorStamp, admin.SecurityStamp ?? "")
            ? admin
            : null;

    internal static IEnumerable<Claim> Marks(ClaimsPrincipal session) =>
        session.FindAll(c => c.Type is LynxfordClaims.ImpersonatorId or LynxfordClaims.ImpersonatorName or LynxfordClaims.ImpersonatorStamp)
            .Select(c => new Claim(c.Type, c.Value));

    internal static void CarryOver(ClaimsPrincipal? from, ClaimsPrincipal? to)
    {
        if (from is null || to?.Identity is not ClaimsIdentity identity || identity.HasClaim(c => c.Type == LynxfordClaims.ImpersonatorId))
            return;
        identity.AddClaims(Marks(from));
    }
}
