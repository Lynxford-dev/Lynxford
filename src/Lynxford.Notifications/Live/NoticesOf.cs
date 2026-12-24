namespace Lynxford.Notifications;

/// <summary>The topic of <see cref="LiveSignals"/> that says: this user's notices have changed.</summary>
public sealed record NoticesOf(Guid UserId);
