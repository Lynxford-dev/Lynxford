namespace Lynxford.Timings;

/// <summary>How long the timings are kept.</summary>
public sealed class OperationTimingsOptions
{
    /// <summary>The totals per hour. 90 days unless changed; <c>TimeSpan.MaxValue</c> is for ever.</summary>
    public TimeSpan KeepTotalsFor { get; set; } = TimeSpan.FromDays(90);

    /// <summary>The slow and broken calls, which name the user. 30 days unless changed.</summary>
    public TimeSpan KeepProblemsFor { get; set; } = TimeSpan.FromDays(30);
}
