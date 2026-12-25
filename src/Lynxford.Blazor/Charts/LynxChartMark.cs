namespace Lynxford.Blazor;

/// <summary>What sets a value of a <see cref="LynxChart"/> apart from the others.</summary>
public enum LynxChartMark
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>Today, this hour: its label stands out.</summary>
    Now,

    /// <summary>It counts less, like a day off: paler than the others.</summary>
    Quiet,
}
