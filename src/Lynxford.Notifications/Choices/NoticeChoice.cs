namespace Lynxford.Notifications;

// Only what the user decided: a kind without a row follows its class, so a default changed there reaches everybody who never chose.
internal sealed class NoticeChoice
{
    // The row of "no letters at all".
    public const string AllKinds = "";

    public Guid UserId { get; init; }

    public required string Kind { get; init; }

    public NoticeChannel Channel { get; init; }

    public bool On { get; set; }
}
