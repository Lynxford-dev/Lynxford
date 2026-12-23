namespace Lynxford.Email;

/// <summary>Everything the journal knows about a letter.</summary>
public sealed record EmailDetails
{
    /// <summary>The same as in the list.</summary>
    public required EmailSummary Summary { get; init; }

    /// <summary>The letter as it was sent; null when it is not kept, or the keys it was encrypted with are lost.</summary>
    public required RenderedLetter? Content { get; init; }

    /// <summary>Every attempt, the first one first.</summary>
    public required IReadOnlyList<EmailTry> Tries { get; init; }

    /// <summary>Where it really went (<see cref="IEmailSettings.RedirectAllTo"/>).</summary>
    public required string? RedirectedTo { get; init; }

    /// <summary>After this it makes no sense, UTC.</summary>
    public required DateTime? ExpiresAt { get; init; }

    /// <summary>The mail service's own id, to look for in its logs.</summary>
    public required string? ProviderId { get; init; }

    /// <summary>The letter this one repeats.</summary>
    public required Guid? RepeatOf { get; init; }
}
