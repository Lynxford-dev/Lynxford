namespace Lynxford.Blazor;

/// <summary>How a <see cref="LynxChart"/> is drawn.</summary>
public enum LynxChartKind
{
    /// <summary>A line, filled below: how something changes, such as a duration or a level.</summary>
    Line,

    /// <summary>A bar for each value: how many there were in each hour or day.</summary>
    Bars,
}
