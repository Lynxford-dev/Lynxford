using Mediator;

namespace Lynxford.Email.Blazor;

/// <summary>Handles <see cref="DrawSample"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class DrawSampleHandler(ILetterCatalog letters) : IQueryHandler<DrawSample, Result<RenderedLetter>>
{
    /// <inheritdoc />
    public async ValueTask<Result<RenderedLetter>> Handle(DrawSample query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return await letters.RenderSampleAsync(query.Key, query.Sample, cancellationToken);
    }
}
