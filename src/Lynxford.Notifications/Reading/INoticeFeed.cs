namespace Lynxford.Notifications;

/// <summary>
/// What one user was told. Seen and read are two things: a look at the list makes everything in it seen, and the number on the bell goes
/// away; read is one notice the user has dealt with.
/// </summary>
public interface INoticeFeed
{
    /// <summary>The newest notices first.</summary>
    /// <param name="userId">Whose.</param>
    /// <param name="scope">Only this <see cref="INotice.Scope"/>, and the notices without one; null is all.</param>
    /// <param name="unreadOnly">Leaves out what is read.</param>
    /// <param name="take">How many at most.</param>
    /// <param name="ct">Cancels it.</param>
    Task<IReadOnlyList<NoticeItem>> GetAsync(Guid userId, string? scope, bool unreadOnly, int take, CancellationToken ct);

    /// <summary>The numbers for a bell.</summary>
    Task<NoticeCounts> CountAsync(Guid userId, string? scope, CancellationToken ct);

    /// <summary>The user has looked at the list.</summary>
    Task SeeAsync(Guid userId, string? scope, CancellationToken ct);

    /// <summary>
    /// The user has dealt with a notice. A shared one is closed for everybody it was sent to. One that is not theirs, or has been withdrawn
    /// meanwhile, changes nothing.
    /// </summary>
    Task ReadAsync(Guid userId, long noticeId, CancellationToken ct);

    /// <summary>
    /// Everything but the shared ones, which somebody confirms one by one: a click made to tidy up one's own list must not take a job away
    /// from the others.
    /// </summary>
    Task ReadAllAsync(Guid userId, string? scope, CancellationToken ct);
}
