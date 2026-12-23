using Lynxford.Operations;

namespace Lynxford.Email.Blazor;

/// <summary>Sends a sample of a letter to a real address.</summary>
public sealed record SendSample(string Key, int Sample, string Address)
    : IOperation<Result<Guid>>
{
    /// <inheritdoc />
    public static string Permission => EmailPermissions.Send;
}
