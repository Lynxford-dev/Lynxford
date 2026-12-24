using Lynxford.Operations;

namespace Lynxford.Notifications.Blazor;

/// <summary>What the signed-in user has chosen to get.</summary>
public sealed record GetNoticeSettings
    : IReadOperation<Result<NoticeSettings>>
{
    /// <inheritdoc />
    public static string Permission => NoticePermissions.Own;
}
