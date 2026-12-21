using Lynxford.Data;
using Microsoft.AspNetCore.Identity;

namespace Lynxford.Identity;

/// <summary>
/// The base of an app's user: an Identity user with a <see cref="Guid"/> key and audit stamps. Derive the app's own user
/// from it and add the app's fields there. Not <see cref="ISoftDelete"/>: a deleted user is anonymized, so the row stays
/// for the history while the name is free again.
/// </summary>
public abstract class LynxfordUser : IdentityUser<Guid>, IEntity<Guid>, IAuditable<Guid>
{
    /// <inheritdoc />
    public DateTime CreatedAt { get; set; }

    /// <inheritdoc />
    public Guid? CreatedBy { get; set; }

    /// <inheritdoc />
    public DateTime? UpdatedAt { get; set; }

    /// <inheritdoc />
    public Guid? UpdatedBy { get; set; }
}
