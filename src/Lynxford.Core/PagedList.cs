namespace Lynxford;

/// <summary>A piece of a long list, and how long the whole list is: what an operation behind a table answers with.</summary>
/// <typeparam name="T">The type of one row.</typeparam>
/// <param name="Items">The rows asked for.</param>
/// <param name="Total">How many there are in all, with the same filters.</param>
public sealed record PagedList<T>(IReadOnlyList<T> Items, int Total);
