using Mediator;

namespace Lynxford.Email.Blazor;

/// <summary>Handles <see cref="ListLetters"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class ListLettersHandler(ILetterCatalog letters) : IQueryHandler<ListLetters, Result<IReadOnlyList<LetterInfo>>>
{
    /// <inheritdoc />
    public ValueTask<Result<IReadOnlyList<LetterInfo>>> Handle(ListLetters query, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Result.Ok(letters.Letters));
}
