using Mediator;

namespace Lynxford.Email.Blazor;

/// <summary>Handles <see cref="ListJournalLetters"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class ListJournalLettersHandler(ILetterCatalog letters) : IQueryHandler<ListJournalLetters, Result<IReadOnlyList<LetterInfo>>>
{
    /// <inheritdoc />
    public ValueTask<Result<IReadOnlyList<LetterInfo>>> Handle(ListJournalLetters query, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Result.Ok(letters.Letters));
}
