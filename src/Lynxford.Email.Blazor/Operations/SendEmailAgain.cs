using Lynxford.Operations;

namespace Lynxford.Email.Blazor;

/// <summary>Sends a letter of the journal once more.</summary>
public sealed record SendEmailAgain(Guid Id)
    : IOperation<Result<Guid>>
{
    /// <inheritdoc />
    public static string Permission => EmailPermissions.Send;
}
