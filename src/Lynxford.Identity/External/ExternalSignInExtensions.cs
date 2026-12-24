using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace Lynxford.Identity;

/// <summary>Sign-in with an external provider such as Google.</summary>
public static class ExternalSignInExtensions
{
    /// <summary>
    /// Signs in with the login the provider returned (<c>GetExternalLoginInfoAsync</c>). The account is found by the
    /// provider's own id (Google's <c>sub</c>), never by email, so a changed address at the provider changes nothing.
    /// Only a first sign-in looks at the email, and only one the provider vouches for (an <c>email_verified</c> claim of
    /// "true"; for Google map it: <c>o.ClaimActions.MapJsonKey("email_verified", "email_verified")</c>): no account →
    /// <paramref name="newUser"/> makes one; an unconfirmed account → its password and every other way in go, and the login is added
    /// (see <paramref name="takenOver"/>); a confirmed account → <see cref="ExternalSignInOutcome.SignInToLink"/>.
    /// </summary>
    /// <param name="signIn">The sign-in manager.</param>
    /// <param name="info">The login the provider returned.</param>
    /// <param name="newUser">Makes the app's user for a new account from the email and the provider's claims (a name).</param>
    /// <param name="isPersistent">Whether the cookie outlives the browser session.</param>
    /// <param name="takenOver">
    /// Corrects an unconfirmed account its real owner now enters: whoever registered it typed its name and the app's other
    /// fields, and without this they stay.
    /// </param>
    public static async Task<ExternalSignInOutcome> ExternalSignInAsync<TUser>(
        this SignInManager<TUser> signIn, ExternalLoginInfo info, Func<string, ClaimsPrincipal, TUser> newUser,
        bool isPersistent = true, Action<TUser, ClaimsPrincipal>? takenOver = null)
        where TUser : LynxfordUser
    {
        ArgumentNullException.ThrowIfNull(signIn);
        ArgumentNullException.ThrowIfNull(info);
        ArgumentNullException.ThrowIfNull(newUser);

        var linked = await signIn.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent, bypassTwoFactor: false);
        if (linked.Succeeded)
            return ExternalSignInOutcome.SignedIn;
        if (linked.RequiresTwoFactor)
            return ExternalSignInOutcome.RequiresTwoFactor;

        var users = signIn.UserManager;
        if (await users.FindByLoginAsync(info.LoginProvider, info.ProviderKey) is not null)
            return ExternalSignInOutcome.NotAllowed;

        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email)
            || !string.Equals(info.Principal.FindFirstValue("email_verified"), "true", StringComparison.OrdinalIgnoreCase))
            return ExternalSignInOutcome.EmailNotVerified;

        var user = await users.FindByEmailAsync(email);
        if (user is { EmailConfirmed: true })
            return ExternalSignInOutcome.SignInToLink;
        if (user is { BlockedAt: not null })
            return ExternalSignInOutcome.NotAllowed;

        if (user is null)
        {
            user = newUser(email, info.Principal);
            user.UserName ??= email;
            user.Email = email;
            user.EmailConfirmed = true;
            if (!(await users.CreateAsync(user)).Succeeded)
                return ExternalSignInOutcome.Failed;
        }
        else
        {
            // Whoever registered this address never proved the mailbox; the provider just did. Nothing set by someone else
            // may open the account its real owner now enters, so it is confirmed only when all of it is gone. Roles and
            // claims stay: nobody gives them to themselves.
            if (await users.HasPasswordAsync(user) && !(await users.RemovePasswordAsync(user)).Succeeded)
                return ExternalSignInOutcome.Failed;
            if (!(await users.RemoveWaysInAsync(user)).Succeeded)
                return ExternalSignInOutcome.Failed;
            user.TwoFactorEnabled = false;
            user.PhoneNumber = null;
            user.PhoneNumberConfirmed = false;
            user.EmailConfirmed = true;
            takenOver?.Invoke(user, info.Principal);
            if (!(await users.UpdateSecurityStampAsync(user)).Succeeded)
                return ExternalSignInOutcome.Failed;
        }

        if (!(await users.AddLoginAsync(user, info)).Succeeded)
            return ExternalSignInOutcome.Failed;
        await signIn.Context.SignOutAsync(IdentityConstants.ExternalScheme);
        await signIn.SignInAsync(user, isPersistent, info.LoginProvider);
        return ExternalSignInOutcome.SignedIn;
    }
}
