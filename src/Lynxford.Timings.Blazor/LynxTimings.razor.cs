using Lynxford.Blazor;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Timings.Blazor;

/// <summary>
/// How long the app's operations take, for an administrator: four charts, the slow and broken calls, and every operation, over a day, a
/// week or 30 days. The last minute is not there yet.
/// </summary>
public sealed partial class LynxTimings : ComponentBase
{
    // From here on a call is written down as slow (the pipeline's telemetry).
    private const double SlowMs = 500;
    private const int ShownHeaviest = 6;

    private int days = 1;
    private IReadOnlyList<LynxChartItem> durations = [];
    private IReadOnlyList<LynxChartItem> counts = [];
    private IReadOnlyList<LynxChartItem> heaviest = [];
    private IReadOnlyList<LynxChartItem> outcomes = [];
    private IReadOnlyDictionary<string, string> names = new Dictionary<string, string>();

    /// <summary>
    /// Finds a name or an address for each of the user ids given, for the column of who sent a slow or broken call. Without it, and for an
    /// id it leaves out, the id itself is shown.
    /// </summary>
    [Parameter] public Func<IReadOnlyList<string>, Task<IReadOnlyDictionary<string, string>>>? UserNames { get; set; }

    /// <summary>What stands before the choice of the period: a line about the page.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    private IReadOnlyList<LynxOption<int>> Spans => [new(1, Texts.Day), new(7, Texts.Week), new(30, Texts.Month)];

    private async Task ShowAsync(TimingsReport report)
    {
        durations = [.. report.Periods.Select(p => Item(p, p.P95Ms, Calls(p.Calls)))];
        counts = [.. report.Periods.Select(p => p.Broken > 0
            ? Item(p, p.Calls, string.Format(Common.Culture, Texts.Broken, p.Broken), LynxTone.Danger)
            : Item(p, p.Calls, null))];
        heaviest = [.. report.Operations.GroupBy(o => o.Operation)
            .Select(g => (Name: g.Key, Total: g.Sum(o => o.AverageMs * o.Calls), Calls: g.Sum(o => o.Calls)))
            .OrderByDescending(o => o.Total).Take(ShownHeaviest)
            .Select(o => new LynxChartItem(o.Name, o.Total, Calls(o.Calls)))];
        var ended = report.Operations.ToLookup(o => o.Outcome is "ok" or "exception" or "cancelled" ? o.Outcome : "refused", o => o.Calls);
        outcomes =
        [
            new(Texts.Succeeded, ended["ok"].Sum(), Tone: LynxTone.Success),
            new(Texts.Refused, ended["refused"].Sum(), Tone: LynxTone.Warning),
            new(Texts.Exception, ended["exception"].Sum(), Tone: LynxTone.Danger),
            new(Texts.Cancelled, ended["cancelled"].Sum()),
        ];

        var users = report.Problems.Select(p => p.UserId).OfType<string>().Distinct().ToList();
        if (UserNames is not null && users.Count > 0) names = await UserNames(users);
    }

    // The last 24 hours lie in two dates, so the hint names the day; on the axis there is room only for the hour.
    private LynxChartItem Item(OperationPeriod period, double? value, string? hint, LynxTone? tone = null)
    {
        var culture = Common.Culture;
        // The middle of a day: one that began an hour off, after the clocks changed, is still that day.
        var at = Texts.Local(days == 1 ? period.From : period.From.AddHours(12));
        var date = at.ToString("M", culture);
        return days == 1
            ? new($"{date}, {at.ToString("t", culture)}", value, hint, tone) { Tick = at.ToString("t", culture) }
            : new($"{at.ToString("dddd", culture)}, {date}", value, hint, tone) { Tick = DateText.ShowShort(DateOnly.FromDateTime(at), culture) };
    }

    // The minute, when the call is among the kept ones; otherwise the hour.
    private static DateTime LastAt(OperationSummary operation, IReadOnlyList<OperationProblem> problems)
    {
        var kept = problems.FirstOrDefault(p => p.Operation == operation.Operation && p.Outcome == operation.Outcome)?.At;
        return kept > operation.LastHour ? kept.Value : operation.LastHour;
    }

    private string Calls(long count) => string.Format(Common.Culture, Texts.Calls, count.ToString("#,0", Common.Culture));

    private string Duration(double milliseconds) => Texts.Duration(milliseconds, Common.Culture);

    private string Ago(DateTime utc) => Texts.Ago(Time.GetUtcNow().UtcDateTime - utc, Common.Culture);

    private string Stamp(DateTime utc) => Texts.Local(utc).ToString("g", Common.Culture);
}
