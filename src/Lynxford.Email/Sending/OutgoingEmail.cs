using System.Net.Mail;

namespace Lynxford.Email;

/// <summary>A letter ready to be handed to the mail service.</summary>
public sealed record OutgoingEmail
{
    /// <summary>
    /// The same at every attempt. A service that can tell a repeated request by a key should get it: when the answer to an
    /// attempt is lost, the next one would deliver the letter twice.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>Who it is from.</summary>
    public required MailAddress From { get; init; }

    /// <summary>Where answers go; null: to <see cref="From"/>.</summary>
    public MailAddress? ReplyTo { get; init; }

    /// <summary>The address.</summary>
    public required string To { get; init; }

    /// <summary>The subject line.</summary>
    public required string Subject { get; init; }

    /// <summary>The letter.</summary>
    public required string Html { get; init; }

    /// <summary>The letter for programs that show no HTML.</summary>
    public required string Text { get; init; }

    /// <summary>
    /// Attach each one inline, with <see cref="LetterPicture.Id"/> as its Content-ID: <see cref="Html"/> shows it by that.
    /// </summary>
    public required IReadOnlyList<LetterPicture> Pictures { get; init; }
}
