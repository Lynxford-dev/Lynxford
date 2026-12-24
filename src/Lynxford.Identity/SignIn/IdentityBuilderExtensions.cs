using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Lynxford.Identity;

/// <summary>Turns Lynxford on for ASP.NET Core Identity.</summary>
public static class IdentityBuilderExtensions
{
    /// <summary>
    /// Lynxford's sign-in rules: a user with <see cref="LynxfordUser.BlockedAt"/> set cannot sign in by any route, a
    /// wrong password always counts towards lockout, and open sessions are re-checked every minute, so a blocked user
    /// or a changed security stamp ends them, in an open Blazor Server tab too (unless the app has registered an
    /// <c>AuthenticationStateProvider</c> of its own). <c>UserManager.DeleteAsync</c> anonymizes the user instead of removing the
    /// row. Adds the <see cref="LynxfordTokenProviders.EmailCode"/> provider, the <see cref="LynxfordClaims.TwoFactor"/>
    /// claim, and leaves <see cref="LynxfordIdentityOptions.RolesThatNeedTwoFactor"/> out of a session without two-factor.
    /// Registers the <see cref="LynxfordRateLimits.SignIn"/> per-IP limit (rejections get 429). Call it on <c>AddIdentity&lt;TUser, TRole&gt;()</c>.
    /// </summary>
    public static IdentityBuilder AddLynxford<TUser>(
        this IdentityBuilder builder, Action<LynxfordIdentityOptions>? configure = null) where TUser : LynxfordUser
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.Configure(configure ?? (_ => { }));
        builder.AddTokenProvider<EmailCodeTokenProvider<TUser>>(LynxfordTokenProviders.EmailCode);
        builder.AddSignInManager<LynxfordSignInManager<TUser>>();
        builder.AddUserManager<LynxfordUserManager<TUser>>();
        if (builder.RoleType is { } role)
            builder.Services.AddScoped(typeof(IRoleClaims), typeof(RoleClaims<>).MakeGenericType(role));
        builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));
        // After every app's own Configure, so an app handler of its own runs too instead of replacing this one.
        builder.Services.PostConfigure<SecurityStampValidatorOptions>(o =>
        {
            var appHandler = o.OnRefreshingPrincipal;
            o.OnRefreshingPrincipal = async context =>
            {
                ImpersonationExtensions.CarryOver(context.CurrentPrincipal, context.NewPrincipal);
                if (appHandler is not null)
                    await appHandler(context);
            };
        });
        // The framework's own provider never asks again; one the app wrote itself stays. AddRazorComponents may come before or after.
        if (builder.Services.LastOrDefault(s => s.ServiceType == typeof(AuthenticationStateProvider)) is not { } known
            || known.ImplementationType == typeof(ServerAuthenticationStateProvider))
            builder.Services.AddScoped<AuthenticationStateProvider, OpenTabs<TUser>>();
        builder.Services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // One bucket per IP: a shared one would let one client lock everyone out of signing in.
            o.AddPolicy(LynxfordRateLimits.SignIn, http =>
            {
                var options = http.RequestServices.GetRequiredService<IOptions<LynxfordIdentityOptions>>().Value;
                return RateLimitPartition.GetFixedWindowLimiter(
                    Client(http.Connection.RemoteIpAddress),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.SignInRequestsPerIp, Window = options.SignInWindow, QueueLimit = 0,
                    });
            });
        });
        return builder;
    }

    // One IPv6 customer is given a whole /64 of addresses: counted one by one, there would be no limit.
    private static string Client(IPAddress? ip)
    {
        if (ip is null) return "unknown";
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        return ip.AddressFamily == AddressFamily.InterNetworkV6 ? Convert.ToHexString(ip.GetAddressBytes(), 0, 8) : ip.ToString();
    }
}
