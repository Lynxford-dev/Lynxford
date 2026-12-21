namespace Lynxford.Identity;

/// <summary>Settings for Lynxford's Identity rules, given to <c>AddLynxford</c>.</summary>
public sealed class LynxfordIdentityOptions
{
    /// <summary>
    /// Roles that count only while the user has two-factor sign-in on: without it they are left out of the user's
    /// session, so <c>[Authorize(Roles = ...)]</c> and <c>IsInRole</c> say no. Empty by default.
    /// </summary>
    public ISet<string> RolesThatNeedTwoFactor { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
}
