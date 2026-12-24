namespace Lynxford.Identity;

/// <summary>The claims Lynxford puts in a signed-in user's session.</summary>
public static class LynxfordClaims
{
    /// <summary>"true" while the account has two-factor sign-in on; rebuilt with the session, so never stale for long.</summary>
    public const string TwoFactor = "two_factor";

    /// <summary>The id of the admin working as this user; absent in a session that is the user's own.</summary>
    public const string ImpersonatorId = "impersonator";

    /// <summary>The user name of the admin working as this user, for a banner.</summary>
    public const string ImpersonatorName = "impersonator_name";

    // The admin's security stamp when they started: "sign out everywhere" and a new password end this session too.
    internal const string ImpersonatorStamp = "impersonator_stamp";
}
