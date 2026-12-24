namespace Lynxford.Notifications;

/// <summary>One kind of notice in a user's settings.</summary>
/// <param name="Kind">The name of its class.</param>
/// <param name="Name">What it is called, from <c>[Display]</c>.</param>
/// <param name="Description">When it comes.</param>
/// <param name="Group">The heading it stands under.</param>
/// <param name="OnSite">It is shown on the site.</param>
/// <param name="CanChooseSite">The user may change that.</param>
/// <param name="ByEmail">It is sent as a letter, unless the user wants no letters at all.</param>
/// <param name="Email">What its class says about letters.</param>
public sealed record NoticeSetting(
    string Kind, string Name, string? Description, string? Group, bool OnSite, bool CanChooseSite, bool ByEmail, NoticeEmail Email)
{
    /// <summary>The user may change whether a letter is sent.</summary>
    public bool CanChooseEmail => Email is NoticeEmail.Off or NoticeEmail.On;
}
