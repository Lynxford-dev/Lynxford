namespace Lynxford.Notifications;

/// <summary>What the user may choose about a kind of notice. Without it: shown on the site until switched off, never sent as a letter.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class NoticeRulesAttribute : Attribute
{
    /// <summary>It cannot be switched off on the site.</summary>
    public bool Always { get; set; }

    /// <summary>Whether it is also sent as a letter. Anything but <see cref="NoticeEmail.Never"/> needs an <see cref="INoticeMailer"/>.</summary>
    public NoticeEmail Email { get; set; }
}
