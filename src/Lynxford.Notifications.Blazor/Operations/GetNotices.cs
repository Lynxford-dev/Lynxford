using Lynxford.Operations;

namespace Lynxford.Notifications.Blazor;

/// <summary>The newest notices of the signed-in user.</summary>
public sealed record GetNotices(string? Scope, bool UnreadOnly, int Take)
    : IReadOperation<Result<IReadOnlyList<NoticeItem>>>
{
    /// <inheritdoc />
    public static string Permission => NoticePermissions.Own;
}
