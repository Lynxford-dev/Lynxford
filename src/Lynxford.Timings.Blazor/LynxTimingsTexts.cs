using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;
using Lynxford.Blazor;

namespace Lynxford.Timings.Blazor;

/// <summary>What the page says, set once in <see cref="LynxfordTimingsBlazorExtensions.AddLynxfordTimingsBlazor"/>.</summary>
public sealed class LynxTimingsTexts
{
    private static readonly ResourceManager English = new("Lynxford.Timings.Blazor.Texts", typeof(LynxTimingsTexts).Assembly);

    /// <summary>The time zone the days begin in and times are shown in; by default that of <c>LynxTexts</c>, or else the server's.</summary>
    public TimeZoneInfo? TimeZone { get; set; }

    /// <summary>What a screen reader says on the choice of the period.</summary>
    public string Period { get => field ?? Say(); set; }

    /// <summary>The period of the last 24 hours.</summary>
    public string Day { get => field ?? Say(); set; }

    /// <summary>The period of the last 7 days.</summary>
    public string Week { get => field ?? Say(); set; }

    /// <summary>The period of the last 30 days.</summary>
    public string Month { get => field ?? Say(); set; }

    /// <summary>Over the chart of durations.</summary>
    public string Durations { get => field ?? Say(); set; }

    /// <summary>Beside it: which duration it is.</summary>
    public string DurationsHint { get => field ?? Say(); set; }

    /// <summary>Before the number of the dashed line, from which a call is slow.</summary>
    public string Slow { get => field ?? Say(); set; }

    /// <summary>Over the chart of counts.</summary>
    public string Counts { get => field ?? Say(); set; }

    /// <summary>Beside it.</summary>
    public string CountsHint { get => field ?? Say(); set; }

    /// <summary>In a hint of a chart; {0} is how many calls there were.</summary>
    public string Calls { get => field ?? Say(); set; }

    /// <summary>In a hint of a chart; {0} is how many of the calls ended with an exception.</summary>
    public string Broken { get => field ?? Say(); set; }

    /// <summary>Over the operations that took the most time.</summary>
    public string Heaviest { get => field ?? Say(); set; }

    /// <summary>Beside it.</summary>
    public string HeaviestHint { get => field ?? Say(); set; }

    /// <summary>Over the shares of the outcomes.</summary>
    public string Outcomes { get => field ?? Say(); set; }

    /// <summary>Every expected failure together, in the shares.</summary>
    public string Refused { get => field ?? Say(); set; }

    /// <summary>Over the list of slow and broken calls.</summary>
    public string Problems { get => field ?? Say(); set; }

    /// <summary>In place of an empty list of them.</summary>
    public string NoProblems { get => field ?? Say(); set; }

    /// <summary>Over the table of all operations.</summary>
    public string All { get => field ?? Say(); set; }

    /// <summary>In place of a chart or a table without values.</summary>
    public string Empty { get => field ?? Say(); set; }

    /// <summary>The column of times.</summary>
    public string When { get => field ?? Say(); set; }

    /// <summary>The column of operations.</summary>
    public string Operation { get => field ?? Say(); set; }

    /// <summary>The column of outcomes.</summary>
    public string Outcome { get => field ?? Say(); set; }

    /// <summary>The column of one call's duration.</summary>
    public string Took { get => field ?? Say(); set; }

    /// <summary>The column of users.</summary>
    public string Who { get => field ?? Say(); set; }

    /// <summary>The column with the number of calls.</summary>
    public string Count { get => field ?? Say(); set; }

    /// <summary>The column of average durations.</summary>
    public string Average { get => field ?? Say(); set; }

    /// <summary>The column of the 95th percentile.</summary>
    public string P95 { get => field ?? Say(); set; }

    /// <summary>What it means, when pointed at.</summary>
    public string P95Hint { get => field ?? Say(); set; }

    /// <summary>The column of the slowest calls.</summary>
    public string Longest { get => field ?? Say(); set; }

    /// <summary>The column that says when it last ended this way.</summary>
    public string Last { get => field ?? Say(); set; }

    /// <summary>An outcome: it went well.</summary>
    public string Succeeded { get => field ?? Say(); set; }

    /// <summary>An outcome: an exception.</summary>
    public string Exception { get => field ?? Say(); set; }

    /// <summary>An outcome: the user left before the end.</summary>
    public string Cancelled { get => field ?? Say(); set; }

    /// <summary><see cref="FailureKind.Validation"/>.</summary>
    public string Validation { get => field ?? Say(); set; }

    /// <summary><see cref="FailureKind.Business"/>.</summary>
    public string Business { get => field ?? Say(); set; }

    /// <summary><see cref="FailureKind.NotFound"/>.</summary>
    public string NotFound { get => field ?? Say(); set; }

    /// <summary><see cref="FailureKind.Forbidden"/>.</summary>
    public string Forbidden { get => field ?? Say(); set; }

    /// <summary><see cref="FailureKind.Conflict"/>.</summary>
    public string Conflict { get => field ?? Say(); set; }

    /// <summary>A duration under a second.</summary>
    public string Milliseconds { get => field ?? Say(); set; }

    /// <summary>A duration under a minute.</summary>
    public string Seconds { get => field ?? Say(); set; }

    /// <summary>A longer one.</summary>
    public string Minutes { get => field ?? Say(); set; }

    /// <summary>A time within the last hour.</summary>
    public string JustNow { get => field ?? Say(); set; }

    /// <summary>A time within the last 24 hours.</summary>
    public string HoursAgo { get => field ?? Say(); set; }

    /// <summary>An earlier one.</summary>
    public string DaysAgo { get => field ?? Say(); set; }

    internal TimeZoneInfo Zone => TimeZone ?? TimeZoneInfo.Local;

    // As Lynxford.Timings writes it down.
    internal (string Text, LynxTone Tone) Of(string outcome) => outcome switch
    {
        "ok" => (Succeeded, LynxTone.Success),
        "exception" => (Exception, LynxTone.Danger),
        "cancelled" => (Cancelled, LynxTone.Info),
        nameof(FailureKind.Validation) => (Validation, LynxTone.Info),
        nameof(FailureKind.Business) => (Business, LynxTone.Info),
        nameof(FailureKind.NotFound) => (NotFound, LynxTone.Info),
        nameof(FailureKind.Forbidden) => (Forbidden, LynxTone.Warning),
        nameof(FailureKind.Conflict) => (Conflict, LynxTone.Info),
        _ => (outcome, LynxTone.Info),
    };

    internal string Duration(double milliseconds, CultureInfo culture) => milliseconds switch
    {
        < 1000 => string.Format(culture, Milliseconds, milliseconds.ToString("0", culture)),
        < 60_000 => string.Format(culture, Seconds, (milliseconds / 1000).ToString("0.0", culture)),
        _ => string.Format(culture, Minutes, (milliseconds / 60_000).ToString("0.0", culture)),
    };

    // The totals know only the hour, so nothing finer is said.
    internal string Ago(TimeSpan ago, CultureInfo culture) => ago switch
    {
        { TotalHours: < 1 } => JustNow,
        { TotalDays: < 1 } => string.Format(culture, HoursAgo, (int)ago.TotalHours),
        _ => string.Format(culture, DaysAgo, (int)ago.TotalDays),
    };

    internal DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    // The property's name is the end of its key.
    private static string Say([CallerMemberName] string name = "") => LynxfordTexts.Say(English, "Lynxford.Timings.Blazor." + name);
}
