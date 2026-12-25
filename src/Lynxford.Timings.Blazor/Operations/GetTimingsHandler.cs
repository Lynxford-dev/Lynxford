using Mediator;

namespace Lynxford.Timings.Blazor;

/// <summary>Handles <see cref="GetTimings"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class GetTimingsHandler(OperationTimings timings, LynxTimingsTexts texts, TimeProvider time)
    : IQueryHandler<GetTimings, Result<TimingsReport>>
{
    private const int ShownProblems = 100;

    /// <inheritdoc />
    public async ValueTask<Result<TimingsReport>> Handle(GetTimings query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var now = time.GetUtcNow().UtcDateTime;
        var from = GetTimings.From(query.Days, now, texts.Zone);
        return new TimingsReport(
            await timings.GetPeriodsAsync(from, now, TimeSpan.FromHours(query.Days == 1 ? 1 : 24), cancellationToken),
            await timings.GetSummaryAsync(from, now, cancellationToken),
            await timings.GetProblemsAsync(from, now, ShownProblems, cancellationToken));
    }
}
