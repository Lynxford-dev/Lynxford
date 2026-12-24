namespace Lynxford.Notifications;

internal sealed class NoticeRecipient
{
    public Guid UserId { get; init; }

    public long NoticeId { get; init; }

    public NoticeRecord? Notice { get; init; }

    public int Times { get; init; } = 1;

    public DateTime? SeenAt { get; init; }

    public DateTime? ReadAt { get; init; }

    public Guid? ReadBy { get; init; }
}
