using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Identity;

/// <summary>Turns Lynxford on for ASP.NET Core Identity.</summary>
public static class IdentityBuilderExtensions
{
    /// <summary>
    /// Lynxford's sign-in rules: a user with <see cref="LynxfordUser.BlockedAt"/> set cannot sign in by any route, a
    /// wrong password always counts towards lockout, and open sessions are re-checked every minute, so a blocked user
    /// or a changed security stamp ends them. <c>UserManager.DeleteAsync</c> anonymizes the user instead of removing the
    /// row. Adds the <see cref="LynxfordTokenProviders.EmailCode"/> provider, the <see cref="LynxfordClaims.TwoFactor"/>
    /// claim, and leaves <see cref="LynxfordIdentityOptions.RolesThatNeedTwoFactor"/> out of a session without two-factor.
    /// Call it on <c>AddIdentity&lt;TUser, TRole&gt;()</c>.
    /// </summary>
    public static IdentityBuilder AddLynxford<TUser>(
        this IdentityBuilder builder, Action<LynxfordIdentityOptions>? configure = null) where TUser : LynxfordUser
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.Configure(configure ?? (_ => { }));
        builder.AddTokenProvider<EmailCodeTokenProvider<TUser>>(LynxfordTokenProviders.EmailCode);
        builder.AddSignInManager<LynxfordSignInManager<TUser>>();
        builder.AddUserManager<LynxfordUserManager<TUser>>();
        builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));
        return builder;
    }
}
