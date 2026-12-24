namespace Lynxford.Notifications;

/// <summary>
/// Something a user should know, a record of its own for every kind:
/// <c>[Display(Name = "A client's key stopped working")] public sealed record KeyBroken(Guid ClientId, string Client) : INotice</c>.
/// <c>[Display]</c> names the kind in the user's settings (Name, Description, GroupName) and must be there, or the app does not start; <see cref="NoticeRulesAttribute"/> says what
/// can be switched off there. The settings remember the name of the class, so renaming it brings back the defaults.
/// </summary>
public interface INotice
{
    /// <summary>One line: what happened. Longer than 300 characters, it is cut.</summary>
    string Title { get; }

    /// <summary>More about it, if there is more to say. Cut at 2000 characters.</summary>
    string? Text => null;

    /// <summary>Where a click leads: a path in the app (<c>/clients/5</c>) or an https address.</summary>
    string? Link => null;

    /// <summary>
    /// The matter it is about: <c>$"key:{ClientId}"</c>. A new notice takes the place of the unread one with the same key, and
    /// <see cref="INoticeSender.WithdrawAsync"/> removes it when the matter is settled. Without a key each notice stands alone.
    /// </summary>
    string? Key => null;

    /// <summary>
    /// The part of the app it belongs to, when a user has several: <c>$"company:{CompanyId}"</c>. A feed can show one scope; a notice
    /// without one is in all of them.
    /// </summary>
    string? Scope => null;
}
