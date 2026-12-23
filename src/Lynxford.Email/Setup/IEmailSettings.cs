namespace Lynxford.Email;

/// <summary>
/// What the letters need from the app's configuration. The app's own settings class implements it, beside
/// <see cref="ISettings"/>: <c>sealed class MailSettings : ISettings, IEmailSettings</c>. Registered as a singleton.
/// </summary>
public interface IEmailSettings
{
    /// <summary>Who the letters are from: <c>The Shop &lt;no-reply@example.com&gt;</c>, or the address alone.</summary>
    string From { get; }

    /// <summary>Where answers go; by default to <see cref="From"/>.</summary>
    string? ReplyTo => null;

    /// <summary>
    /// Every letter goes to this address instead, with the real one in the subject, so a test cannot write to a customer.
    /// Outside of production the app does not start without it. Empty in production.
    /// </summary>
    string? RedirectAllTo { get; }

    /// <summary>Lets an app outside of production write to real addresses.</summary>
    bool AllowRealAddresses => false;
}
