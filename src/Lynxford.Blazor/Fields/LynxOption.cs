namespace Lynxford.Blazor;

/// <summary>One of the values a field offers: <c>new(TaxSystem.General, "General", "VAT and profit tax")</c>.</summary>
/// <typeparam name="T">The value's type.</typeparam>
/// <param name="Value">The value.</param>
/// <param name="Text">What the user reads.</param>
/// <param name="Hint">A few more words about it. A native list (<see cref="LynxSelect{T}"/>) has no room for them.</param>
public sealed record LynxOption<T>(T Value, string Text, string? Hint = null);
