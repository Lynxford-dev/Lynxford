using Lynxford.Operations;

namespace Lynxford.Notifications.Blazor;

/// <summary>The signed-in user has dealt with a notice; a shared one is closed for all.</summary>
public sealed record ReadNotice(long Id)
    : IOperation<Result>
{
    /// <inheritdoc />
    public static string Permission => NoticePermissions.Own;
}
