namespace Lynxford.Blazor;

/// <summary>Which rows a <see cref="LynxTable{T}"/> needs now.</summary>
/// <param name="Sort">The <see cref="LynxColumn{T}.Sort"/> of the column to sort by; null when none is chosen.</param>
/// <param name="Descending">From the largest.</param>
/// <param name="Skip">How many rows to leave out.</param>
/// <param name="Take">How many to return after them.</param>
public readonly record struct LynxTableQuery(string? Sort, bool Descending, int Skip, int Take);
