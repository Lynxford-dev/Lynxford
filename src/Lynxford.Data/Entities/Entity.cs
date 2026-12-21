namespace Lynxford.Data;

/// <summary>
/// The usual base of an entity: a key and the domain events it raises. Add <see cref="ISoftDelete"/> and the like as
/// interfaces, or derive from <see cref="AuditableEntity{TId, TUserId}"/>; an app with one common mix of them declares
/// its own base once (<c>AppEntity : AuditableEntity&lt;Guid, Guid&gt;, ISoftDelete</c>).
/// </summary>
/// <typeparam name="TId">The key's type. A <see cref="Guid"/> key left empty is generated when the entity is added.</typeparam>
public abstract class Entity<TId> : IEntity<TId>, IHasDomainEvents where TId : notnull
{
    /// <inheritdoc />
    public TId Id { get; init; } = default!;

    /// <inheritdoc />
    public ICollection<IDomainEvent> DomainEvents { get; } = [];
}
