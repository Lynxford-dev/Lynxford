namespace Lynxford.Blazor;

/// <summary>How much of the time a <see cref="LynxScheduler{T}"/> shows.</summary>
public enum LynxSchedulerView
{
    /// <summary>Whole weeks of a month, a cell for a day.</summary>
    Month = 0,

    /// <summary>A week by hours.</summary>
    Week,

    /// <summary>One day by hours.</summary>
    Day,
}
