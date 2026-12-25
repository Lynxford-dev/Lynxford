namespace Lynxford.Notifications;

/// <summary>The numbers for a bell.</summary>
/// <param name="Unread">Not dealt with yet.</param>
/// <param name="Newest">The latest unread one, to be shown as it comes.</param>
public sealed record NoticeCounts(int Unread, NoticeItem? Newest);
