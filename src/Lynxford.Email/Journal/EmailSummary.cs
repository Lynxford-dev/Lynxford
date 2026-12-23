namespace Lynxford.Email;

/// <summary>A letter in the list of the journal. Times are UTC.</summary>
public sealed record EmailSummary
{
    /// <summary>Its id.</summary>
    public required Guid Id { get; init; }

    /// <summary>Who it is for.</summary>
    public required string To { get; init; }

    /// <summary><see cref="LetterInfo.Key"/>.</summary>
    public required string Letter { get; init; }

    /// <summary>What people call the letter.</summary>
    public required string LetterName { get; init; }

    /// <summary>The subject line; null when it is not kept, or the keys it was encrypted with are lost.</summary>
    public required string? Subject { get; init; }

    /// <summary>False: what is written in it is not kept (<see cref="ILetter.KeepContent"/>), so there is nothing to show or send again.</summary>
    public required bool KeepContent { get; init; }

    /// <summary>Where it is on its way.</summary>
    public required EmailStatus Status { get; init; }

    /// <summary>When the app sent it.</summary>
    public required DateTime QueuedAt { get; init; }

    /// <summary>When the mail service took it.</summary>
    public required DateTime? SentAt { get; init; }

    /// <summary>When it is tried next; null when it is not going to be.</summary>
    public required DateTime? NextAttemptAt { get; init; }

    /// <summary>How many times it was tried.</summary>
    public required int Attempts { get; init; }

    /// <summary>Why the last attempt failed, or what the service reported.</summary>
    public required string? Problem { get; init; }
}
