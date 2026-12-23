using System.Net.Mail;

namespace Lynxford.Email;

// The addresses of IEmailSettings, read once; EmailStartup asks for them first, so a misspelt one stops the app at its start.
internal sealed class EmailAddresses(IEmailSettings settings)
{
    public MailAddress From { get; } = Read(settings.From, nameof(settings.From))
        ?? throw new InvalidOperationException($"Say who the letters are from: {nameof(IEmailSettings)}.{nameof(settings.From)} is empty.");

    public MailAddress? ReplyTo { get; } = Read(settings.ReplyTo, nameof(settings.ReplyTo));

    public string? RedirectAllTo { get; } = Read(settings.RedirectAllTo, nameof(settings.RedirectAllTo))?.Address;

    private static MailAddress? Read(string? text, string name) =>
        string.IsNullOrWhiteSpace(text) ? null
        : MailAddress.TryCreate(text, out var address) ? address
        : throw new InvalidOperationException($"{nameof(IEmailSettings)}.{name} is not an email address: \"{text}\".");
}
