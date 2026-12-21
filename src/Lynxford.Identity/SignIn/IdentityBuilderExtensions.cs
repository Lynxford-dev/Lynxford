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
    /// row. Call it on <c>AddIdentity&lt;TUser, TRole&gt;()</c>.
    /// </summary>
    public static IdentityBuilder AddLynxford<TUser>(this IdentityBuilder builder) where TUser : LynxfordUser
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddSignInManager<LynxfordSignInManager<TUser>>();
        builder.AddUserManager<LynxfordUserManager<TUser>>();
        builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));
        return builder;
    }
}
