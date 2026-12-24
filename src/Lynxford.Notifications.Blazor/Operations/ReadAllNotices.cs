using Lynxford.Operations;

namespace Lynxford.Notifications.Blazor;

/// <summary>The signed-in user has dealt with everything that is only theirs.</summary>
public sealed record ReadAllNotices(string? Scope)
    : IOperation<Result>
{
    /// <inheritdoc />
    public static string Permission => NoticePermissions.Own;
}
