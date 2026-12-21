namespace Lynxford.Identity;

/// <summary>Settings for Lynxford's Identity rules, given to <c>AddLynxford</c>.</summary>
public sealed class LynxfordIdentityOptions
{
    /// <summary>
    /// Roles that count only while the user has two-factor sign-in on: without it they are left out of the user's
    /// session, so <c>[Authorize(Roles = ...)]</c> and <c>IsInRole</c> say no. Empty by default.
    /// </summary>
    public ISet<string> RolesThatNeedTwoFactor { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// How many requests one IP may make to the <see cref="LynxfordRateLimits.SignIn"/> pages per
    /// <see cref="SignInWindow"/>; more get 429. Lockout stops guessing one account; this stops one client trying many.
    /// </summary>
    public int SignInRequestsPerIp { get; set; } = 30;

    /// <summary>The window <see cref="SignInRequestsPerIp"/> counts in.</summary>
    public TimeSpan SignInWindow { get; set; } = TimeSpan.FromMinutes(15);
}
