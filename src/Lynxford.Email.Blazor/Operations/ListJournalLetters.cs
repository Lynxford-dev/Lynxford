using Lynxford.Operations;

namespace Lynxford.Email.Blazor;

/// <summary>The names of the letters, for the filter of the journal: who reads the journal may not be allowed to see the gallery.</summary>
public sealed record ListJournalLetters
    : IReadOperation<Result<IReadOnlyList<LetterInfo>>>
{
    /// <inheritdoc />
    public static string Permission => EmailPermissions.Read;
}
