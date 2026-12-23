namespace Lynxford.Blazor;

/// <summary>What a <see cref="LynxScheduler{T}"/> asks its operation for.</summary>
/// <param name="From">The first day on the screen.</param>
/// <param name="To">The last one, included.</param>
public readonly record struct LynxSchedulerQuery(DateOnly From, DateOnly To);
