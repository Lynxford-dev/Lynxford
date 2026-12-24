namespace Lynxford.Notifications;

/// <summary>What one user gets.</summary>
/// <param name="Letters">False: no letters at all, but for the kinds that are always sent.</param>
/// <param name="Kinds">Every kind the app has, in groups.</param>
public sealed record NoticeSettings(bool Letters, IReadOnlyList<NoticeSetting> Kinds);
