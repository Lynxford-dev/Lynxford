namespace Lynxford.Data;

/// <summary>An entity that remembers when it was created and last changed, and by whom. Stamped on save.</summary>
/// <typeparam name="TUserId">The user id's type: <see cref="Guid"/>, <see cref="int"/>, <see cref="long"/>.</typeparam>
public interface IAuditable<TUserId> where TUserId : struct
{
    /// <summary>When the entity was first saved (UTC).</summary>
    DateTime CreatedAt { get; set; }

    /// <summary>Who saved it first; null when no user was signed in (a background job, a seed).</summary>
    TUserId? CreatedBy { get; set; }

    /// <summary>When it was last changed (UTC); null until the first change.</summary>
    DateTime? UpdatedAt { get; set; }

    /// <summary>Who changed it last; null until the first change or when no user was signed in.</summary>
    TUserId? UpdatedBy { get; set; }
}
