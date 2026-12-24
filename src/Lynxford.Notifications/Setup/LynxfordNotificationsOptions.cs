namespace Lynxford.Notifications;

/// <summary>Given to <c>AddLynxfordNotifications</c>.</summary>
public sealed class LynxfordNotificationsOptions
{
    /// <summary>How long a notice is kept, read or not; <c>TimeSpan.MaxValue</c> is for ever.</summary>
    public TimeSpan KeepFor { get; set; } = TimeSpan.FromDays(90);
}
