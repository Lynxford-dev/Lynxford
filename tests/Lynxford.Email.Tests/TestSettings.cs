namespace Lynxford.Email.Tests;

// The app's settings, given by the test instead of a configuration.
internal sealed class TestSettings : IEmailSettings
{
    public string From { get; init; } = "The Shop <shop@example.com>";
    public string? ReplyTo { get; init; }
    public string? RedirectAllTo { get; init; }
    public bool AllowRealAddresses { get; init; }
}
