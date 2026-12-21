namespace Lynxford.Identity;

/// <summary>The rate-limit policies <c>AddLynxford</c> registers.</summary>
public static class LynxfordRateLimits
{
    /// <summary>
    /// Requests to the sign-in pages per client IP: <c>[EnableRateLimiting(LynxfordRateLimits.SignIn)]</c> on every page
    /// that takes a password, a code or an email (sign-in, 2FA, sign-up, reset, confirm), with <c>app.UseRateLimiter()</c>.
    /// Behind a proxy, set up forwarded headers first, or every client shares the proxy's IP and one bucket.
    /// </summary>
    public const string SignIn = "lynxford-sign-in";
}
