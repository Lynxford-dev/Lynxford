namespace Lynxford.Data;

/// <summary>
/// An entity that is never removed from the database: removing it sets <see cref="DeletedAt"/>, and queries skip it.
/// Read deleted rows with <c>IgnoreQueryFilters([ISoftDelete.FilterName])</c>. Tracked children follow the map:
/// cascade deletes a child that is not <see cref="ISoftDelete"/> for good, Restrict blocks the removal.
/// </summary>
public interface ISoftDelete
{
    /// <summary>The name of the query filter that hides deleted rows.</summary>
    const string FilterName = "SoftDelete";

    /// <summary>When the entity was removed (UTC); null while it is alive.</summary>
    DateTime? DeletedAt { get; set; }
}
