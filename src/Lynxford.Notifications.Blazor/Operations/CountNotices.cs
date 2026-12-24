using Lynxford.Operations;

namespace Lynxford.Notifications.Blazor;

/// <summary>The numbers on the bell of the signed-in user.</summary>
public sealed record CountNotices(string? Scope)
    : IReadOperation<Result<NoticeCounts>>
{
    /// <inheritdoc />
    public static string Permission => NoticePermissions.Own;
}
