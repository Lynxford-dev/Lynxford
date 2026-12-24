using Lynxford.Operations;

namespace Lynxford.Notifications.Blazor;

/// <summary>Switches all letters of the signed-in user on or off.</summary>
public sealed record ChooseLetters(bool Enabled)
    : IOperation<Result>
{
    /// <inheritdoc />
    public static string Permission => NoticePermissions.Own;
}
