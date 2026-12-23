using Lynxford.Operations;

namespace Lynxford.Email.Blazor;

/// <summary>One letter of the journal, with its text and its attempts.</summary>
public sealed record GetEmail(Guid Id)
    : IReadOperation<Result<EmailDetails>>
{
    /// <inheritdoc />
    public static string Permission => EmailPermissions.Read;
}
