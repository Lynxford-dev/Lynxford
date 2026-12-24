using Lynxford.Data;
using Microsoft.AspNetCore.Identity;

namespace Lynxford.Identity;

/// <summary>
/// The base of an app's user: an Identity user with a <see cref="Guid"/> key and audit stamps. Derive the app's own user
/// from it and add the app's fields there. Not <see cref="ISoftDelete"/>: <c>UserManager.DeleteAsync</c> anonymizes the
/// user, so the row stays for the history while the name is free again.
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

    /// <summary>
    /// When an admin blocked the user (UTC); null while they may sign in. A blocked user cannot sign in by any route, and
    /// their open sessions end at the next security stamp check (within a minute).
    /// </summary>
    public DateTime? BlockedAt { get; set; }

    /// <summary>When the user was deleted (UTC); null while they exist. A deleted user's row stays, anonymized.</summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// Clears the app's personal fields when the user is deleted: every field the app added (a name, a photo). Empty when
    /// there are none. Identity's own fields are cleared by Lynxford.
    /// </summary>
    protected internal abstract void Anonymize();
}
