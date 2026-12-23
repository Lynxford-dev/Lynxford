using Lynxford.Operations;

namespace Lynxford.Email.Blazor;

/// <summary>Every letter the app can send.</summary>
public sealed record ListLetters
    : IReadOperation<Result<IReadOnlyList<LetterInfo>>>
{
    /// <inheritdoc />
    public static string Permission => EmailPermissions.Samples;
}
