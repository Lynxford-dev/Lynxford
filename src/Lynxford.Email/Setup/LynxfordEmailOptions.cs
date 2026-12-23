using System.Net.Mail;

namespace Lynxford.Email;

/// <summary>Settings for the letters, given to <c>AddLynxfordEmail</c>.</summary>
public sealed class LynxfordEmailOptions
{
    /// <summary>Who the letters are from: <c>new MailAddress("no-reply@example.com", "The Shop")</c>. Required.</summary>
    public MailAddress? From { get; set; }

    /// <summary>Where answers go; by default to <see cref="From"/>.</summary>
    public MailAddress? ReplyTo { get; set; }

    /// <summary>
    /// Every letter goes to this address instead, with the real one in the subject, so a test cannot write to a customer.
    /// Outside of production the app does not start without it.
    /// </summary>
    public string? RedirectAllTo { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value; }

    /// <summary>Lets an app outside of production write to real addresses.</summary>
    public bool AllowRealAddresses { get; set; }

    /// <summary>How long the journal keeps a letter.</summary>
    public TimeSpan KeepFor { get; set; } = TimeSpan.FromDays(90);

    /// <summary>
    /// How long to wait after each failed attempt; when the list ends, the letter has failed. By default seven attempts
    /// within half a day.
    /// </summary>
    public IReadOnlyList<TimeSpan> RetryDelays { get; set; } =
    [
        TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15),
        TimeSpan.FromHours(1), TimeSpan.FromHours(3), TimeSpan.FromHours(8),
    ];

    /// <summary>The colours of the letters.</summary>
    public LetterTheme Theme { get; set; } = new();
}
