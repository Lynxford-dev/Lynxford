namespace Lynxford.Notifications;

/// <summary>What each user wants to be told, and how.</summary>
public interface INoticeChoices
{
    /// <summary>The user's settings.</summary>
    Task<NoticeSettings> GetAsync(Guid userId, CancellationToken ct);

    /// <summary>Switches one kind on or off. A kind that does not exist, or may not be switched, is a failure.</summary>
    Task<Result> SetAsync(Guid userId, string kind, NoticeChannel channel, bool enabled, CancellationToken ct);

    /// <summary>All letters at once. What was chosen for each kind is kept and holds again when they are switched back on.</summary>
    Task SetLettersAsync(Guid userId, bool enabled, CancellationToken ct);
}
