using Lynxford.Data;

namespace Lynxford.Email;

// One letter to one person: the queue and the journal in one row. What is written in it is sealed; who got it and when is not.
internal sealed class EmailRecord : Entity<Guid>
{
    public required string To { get; init; }

    // Where it really went, when the options send every letter to one address.
    public string? RedirectedTo { get; set; }

    public required string Letter { get; init; }

    // Only for the cooldown: ILetter.Purpose.
    public string? Purpose { get; init; }

    public required byte[] Subject { get; set; }

    public required byte[] Body { get; set; }

    // False: a code or a link that lets somebody in. Never shown, and erased as soon as it is not needed for sending.
    public required bool KeepContent { get; init; }

    public EmailStatus Status { get; set; }

    public required DateTime QueuedAt { get; init; }

    public DateTime? ExpiresAt { get; init; }

    // Queued: when to try next. While an attempt runs it is moved ahead, so nobody else takes the letter.
    public required DateTime NextAttemptAt { get; set; }

    // When the upkeep last gave it a new job, because the first one seemed to be lost.
    public DateTime? FoundAt { get; set; }

    public DateTime? SentAt { get; set; }

    public string? ProviderId { get; set; }

    // What the mail service said after it had taken the letter.
    public string? Report { get; set; }

    public Guid? RepeatOf { get; init; }

    public ICollection<EmailAttempt> Attempts { get; } = [];

    // Nothing will be sent after this.
    public void Finish(EmailStatus status)
    {
        Status = status;
        if (!KeepContent) (Subject, Body) = ([], []);
    }
}
