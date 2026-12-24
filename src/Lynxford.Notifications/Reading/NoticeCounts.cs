namespace Lynxford.Notifications;

/// <summary>The numbers for a bell.</summary>
/// <param name="Unseen">Come since the user last looked at the list.</param>
/// <param name="Unread">Not dealt with yet, seen or not.</param>
/// <param name="Newest">The latest unseen one, to be shown as it comes.</param>
public sealed record NoticeCounts(int Unseen, int Unread, NoticeItem? Newest);
