namespace Lynxford.Data;

/// <summary>An <see cref="Entity{TId}"/> that remembers when it was created and last changed, and by whom.</summary>
/// <typeparam name="TId">The key's type.</typeparam>
/// <typeparam name="TUserId">The user id's type, the same one <c>UseLynxford&lt;TUserId&gt;</c> is called with.</typeparam>
public abstract class AuditableEntity<TId, TUserId> : Entity<TId>, IAuditable<TUserId>
    where TId : notnull
    where TUserId : struct
{
    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public TUserId? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }

    /// <inheritdoc />
    public TUserId? UpdatedBy { get; set; }
}
