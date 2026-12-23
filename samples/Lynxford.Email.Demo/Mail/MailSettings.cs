namespace Lynxford.Email.Demo.Mail;

// The section "Mail": what the package needs and what our own transport needs, in one class.
internal sealed class MailSettings : ISettings, IEmailSettings, ISmtpSettings
{
    public static string Section => "Mail";

    public required string From { get; init; }
    public string? RedirectAllTo { get; init; }

    // Without a mail server nothing leaves this process. With one, the demo asks for RedirectAllTo.
    public bool AllowRealAddresses => string.IsNullOrEmpty(Host);

    public string? Host { get; init; }
    public int Port { get; init; } = 25;
    public string? User { get; init; }
    public string? Password { get; init; }
}
