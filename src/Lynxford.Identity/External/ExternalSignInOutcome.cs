namespace Lynxford.Identity;

/// <summary>How <c>ExternalSignInAsync</c> ended, for the page to choose where to go.</summary>
public enum ExternalSignInOutcome
{
    /// <summary>Signed in: an existing link, a new account, or an unconfirmed account the provider just proved.</summary>
    SignedIn,

    /// <summary>The account has two-factor on: send the user to the code page.</summary>
    RequiresTwoFactor,

    /// <summary>The account exists but may not sign in now (blocked, locked out).</summary>
    NotAllowed,

    /// <summary>The provider gave no email it vouches for: no account is created or linked.</summary>
    EmailNotVerified,

    /// <summary>
    /// A confirmed account already has this email: its owner signs in as usual and links the provider from their
    /// security page. Linking it here would hand the account to whoever controls the provider account.
    /// </summary>
    SignInToLink,

    /// <summary>Creating the account or adding the link failed (a validator said no).</summary>
    Failed,
}
