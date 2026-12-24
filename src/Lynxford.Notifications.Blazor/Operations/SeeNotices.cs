using Lynxford.Operations;

namespace Lynxford.Notifications.Blazor;

/// <summary>The signed-in user has looked at the list.</summary>
public sealed record SeeNotices(string? Scope)
    : IOperation<Result>
{
    /// <inheritdoc />
    public static string Permission => NoticePermissions.Own;
}
