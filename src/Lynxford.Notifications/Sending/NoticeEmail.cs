namespace Lynxford.Notifications;

/// <summary>Whether a kind of notice is also sent as a letter.</summary>
public enum NoticeEmail
{
    /// <summary>Never, and the settings do not offer it.</summary>
    Never,

    /// <summary>Only to those who switched it on.</summary>
    Off,

    /// <summary>To everybody but those who switched it off.</summary>
    On,

    /// <summary>To everybody, whatever they chose: the user must learn of it.</summary>
    Always,
}
