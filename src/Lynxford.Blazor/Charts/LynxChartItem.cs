namespace Lynxford.Blazor;

/// <summary>One value of a chart: <c>new("14:00", 320, "118 calls")</c>.</summary>
/// <param name="Label">What it belongs to, as the user reads it: an hour, a day, a name.</param>
/// <param name="Value">How much. Null when it is not known: a gap, which is not a zero.</param>
/// <param name="Hint">A few more words, shown under the pointer.</param>
/// <param name="Tone">Its colour, when it means something good or bad. The accent when not given.</param>
public sealed record LynxChartItem(string Label, double? Value, string? Hint = null, LynxTone? Tone = null)
{
    /// <summary>
    /// What stands under it on the axis of a <see cref="LynxChart"/> instead of the label: a few letters, a line break makes two lines.
    /// Labels of up to three letters are all shown for up to 16 values, longer ones for up to 8.
    /// </summary>
    public string? Tick { get; init; }

    /// <summary>What sets it apart in a <see cref="LynxChart"/>.</summary>
    public LynxChartMark Mark { get; init; }
}
