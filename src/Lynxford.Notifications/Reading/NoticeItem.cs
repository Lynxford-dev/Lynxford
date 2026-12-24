namespace Lynxford.Notifications;

/// <summary>A notice as one user sees it.</summary>
/// <param name="Id">Its number; a later one is larger.</param>
/// <param name="Kind">The name of its class.</param>
/// <param name="Title">What happened.</param>
/// <param name="Text">More about it.</param>
/// <param name="Link">Where a click leads.</param>
/// <param name="SentAt">When, in UTC.</param>
/// <param name="Times">How often it has happened since the user last read about it: 1, or more when it took the place of unread ones.</param>
/// <param name="Shared">The first to confirm it closes it for all.</param>
/// <param name="ReadAt">When it was read, in UTC; null while it is unread.</param>
/// <param name="ReadBy">Who read it: for a shared one perhaps somebody else.</param>
public sealed record NoticeItem(
    long Id, string Kind, string Title, string? Text, string? Link, DateTime SentAt, int Times, bool Shared, DateTime? ReadAt, Guid? ReadBy);
