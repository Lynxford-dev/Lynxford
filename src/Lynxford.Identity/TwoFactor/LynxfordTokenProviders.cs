namespace Lynxford.Identity;

/// <summary>The token providers <c>AddLynxford</c> registers, by the name Identity's methods take.</summary>
public static class LynxfordTokenProviders
{
    /// <summary>
    /// A 6-digit code for a letter, alive 10 to 15 minutes: <c>TwoFactorSignInAsync(EmailCode, code, ...)</c>, or
    /// <c>GenerateUserTokenAsync</c> / <c>VerifyUserTokenAsync</c> with a purpose of the app's own (confirming an email).
    /// Changing the password or the security stamp kills every code already sent.
    /// </summary>
    public const string EmailCode = "EmailCode";
}
