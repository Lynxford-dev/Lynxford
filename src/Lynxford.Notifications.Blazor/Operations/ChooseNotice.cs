using Lynxford.Operations;

namespace Lynxford.Notifications.Blazor;

/// <summary>Switches one kind of notice on or off for the signed-in user.</summary>
public sealed record ChooseNotice(string Kind, NoticeChannel Channel, bool Enabled)
    : IOperation<Result>
{
    /// <inheritdoc />
    public static string Permission => NoticePermissions.Own;
}
