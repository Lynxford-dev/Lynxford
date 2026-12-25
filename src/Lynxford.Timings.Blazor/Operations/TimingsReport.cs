namespace Lynxford.Timings.Blazor;

/// <summary>What the page shows for one period.</summary>
/// <param name="Periods">Its hours or days, the quiet ones too.</param>
/// <param name="Operations">Every operation and how it ended, the one that took the most time altogether first.</param>
/// <param name="Problems">The latest slow and broken calls, newest first.</param>
public sealed record TimingsReport(
    IReadOnlyList<OperationPeriod> Periods, IReadOnlyList<OperationSummary> Operations, IReadOnlyList<OperationProblem> Problems);
