namespace Lynxford.Data;

/// <summary>
/// An entity with a key Lynxford can use: <c>FindOrNotFoundAsync(id)</c> loads one by it. Derive from
/// <see cref="Entity{TId}"/> when the entity's base class is free; implement this when it is taken (<c>IdentityUser</c>).
/// </summary>
/// <typeparam name="TId">The key's type: <see cref="Guid"/>, <see cref="int"/>, <see cref="long"/>.</typeparam>
public interface IEntity<TId> where TId : notnull
{
    /// <summary>The primary key.</summary>
    TId Id { get; }
}
