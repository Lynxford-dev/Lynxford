namespace Lynxford.Email;

/// <summary>Where a letter is on its way.</summary>
public enum EmailStatus
{
    /// <summary>Waits for its first attempt or for the next one.</summary>
    Queued,

    /// <summary>The mail service took it. Whether it arrived is known only if the service reports it.</summary>
    Sent,

    /// <summary>The service reported that it is in the mailbox.</summary>
    Delivered,

    /// <summary>The service reported that the mailbox refused it.</summary>
    Bounced,

    /// <summary>Every attempt failed, or the service will never take it.</summary>
    Failed,

    /// <summary>It could not be sent while it made sense (<see cref="ILetter.ValidFor"/>).</summary>
    Expired,
}
