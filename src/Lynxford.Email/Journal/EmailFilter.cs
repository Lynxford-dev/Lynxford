namespace Lynxford.Email;

/// <summary>Which letters of the journal to show, the newest first.</summary>
public sealed record EmailFilter
{
    /// <summary>A part of the address.</summary>
    public string? To { get; init; }

    /// <summary><see cref="LetterInfo.Key"/>s; empty: every letter.</summary>
    public IReadOnlyList<string> Letters { get; init; } = [];

    /// <summary>Empty: any.</summary>
    public IReadOnlyList<EmailStatus> Statuses { get; init; } = [];

    /// <summary>How many to leave out.</summary>
    public int Skip { get; init; }

    /// <summary>How many to return after them.</summary>
    public int Take { get; init; } = 50;
}
