namespace Lynxford.Identity;

/// <summary>The claims Lynxford puts in a signed-in user's session.</summary>
public static class LynxfordClaims
{
    /// <summary>"true" while the account has two-factor sign-in on; rebuilt with the session, so never stale for long.</summary>
    public const string TwoFactor = "two_factor";
}
