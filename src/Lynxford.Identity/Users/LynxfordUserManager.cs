using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Lynxford.Identity;

// Identity's user manager whose DeleteAsync anonymizes: the row stays, so CreatedBy and history still point somewhere,
// while no personal data is kept and the name and external logins are free to sign up with again.
internal sealed class LynxfordUserManager<TUser>(
    IUserStore<TUser> store,
    IOptions<IdentityOptions> optionsAccessor,
    IPasswordHasher<TUser> passwordHasher,
    IEnumerable<IUserValidator<TUser>> userValidators,
    IEnumerable<IPasswordValidator<TUser>> passwordValidators,
    ILookupNormalizer keyNormalizer,
    IdentityErrorDescriber errors,
    IServiceProvider services,
    ILogger<UserManager<TUser>> logger)
    : UserManager<TUser>(store, optionsAccessor, passwordHasher, userValidators, passwordValidators, keyNormalizer,
        errors, services, logger)
    where TUser : LynxfordUser
{
    private readonly TimeProvider time = services.GetService<TimeProvider>() ?? TimeProvider.System;

    public override async Task<IdentityResult> DeleteAsync(TUser user)
    {
        ArgumentNullException.ThrowIfNull(user);

        // The EF store saves inside every call. Switched off, the whole deletion is one save: all of it or nothing. The
        // store is generic over the app's types, so its two members are reached by name
        // (not promised by Microsoft: see "reflection" in docs/backlog.md).
        var autoSave = Store.GetType().GetProperty(nameof(UserStore<IdentityUser>.AutoSaveChanges));
        var context = Store.GetType().GetProperty(nameof(UserStore<IdentityUser>.Context))?.GetValue(Store);
        if (autoSave is null || context is not DbContext db)
            return await AnonymizeAsync(user);

        var before = autoSave.GetValue(Store);
        var stamp = user.ConcurrencyStamp;
        var entry = db.Entry(user);
        var (values, state) = (entry.CurrentValues.Clone(), entry.State);
        var changedByApp = db.ChangeTracker.Entries().Where(e => e.State != EntityState.Unchanged).Select(e => e.Entity)
            .ToHashSet(ReferenceEqualityComparer.Instance);
        var deleted = false;
        autoSave.SetValue(Store, false);
        try
        {
            var result = await AnonymizeAsync(user);
            if (!result.Succeeded)
                return result;
            await RemoveTokensAsync(db, user.Id);
            // Every step gave the user a new stamp; the save must look for the one the row still has.
            db.Entry(user).Property(u => u.ConcurrencyStamp).OriginalValue = stamp;
            await db.SaveChangesAsync(CancellationToken);
            deleted = true;
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            return IdentityResult.Failed(ErrorDescriber.ConcurrencyFailure());
        }
        finally
        {
            autoSave.SetValue(Store, before);
            if (!deleted) TakeBack(db, entry, values, state, changedByApp);
        }
    }

    // A role taken away has to leave the sessions that have it. An open Blazor Server tab keeps the roles it was opened with, so
    // the session ends, and the user signs in again without the role.
    public override async Task<IdentityResult> RemoveFromRoleAsync(TUser user, string role)
    {
        var result = await base.RemoveFromRoleAsync(user, role);
        return result.Succeeded ? await UpdateSecurityStampAsync(user) : result;
    }

    public override async Task<IdentityResult> RemoveFromRolesAsync(TUser user, IEnumerable<string> roles)
    {
        var taken = roles.ToList();
        var result = await base.RemoveFromRolesAsync(user, taken);
        return result.Succeeded && taken.Count > 0 ? await UpdateSecurityStampAsync(user) : result;
    }

    // A code of six digits is safe only while the guesses are counted. TwoFactorSignInAsync counts its own; a code for a purpose
    // of the app's own (confirming an address) is counted here, towards the same lockout.
    public override async Task<bool> VerifyUserTokenAsync(TUser user, string tokenProvider, string purpose, string token)
    {
        var counted = tokenProvider == LynxfordTokenProviders.EmailCode && purpose != "TwoFactor" && SupportsUserLockout;
        if (counted && await IsLockedOutAsync(user)) return false;
        var right = await base.VerifyUserTokenAsync(user, tokenProvider, purpose, token);
        if (counted && !right) await AccessFailedAsync(user);
        return right;
    }

    // The context lives on after a deletion that failed, and its next save must not finish it. What the app had changed stays.
    private static void TakeBack(DbContext db, EntityEntry<TUser> user, PropertyValues values, EntityState state, HashSet<object> changedByApp)
    {
        foreach (var entry in db.ChangeTracker.Entries().Where(e => e.Entity != user.Entity && !changedByApp.Contains(e.Entity)).ToList())
        {
            if (entry.State == EntityState.Modified) entry.CurrentValues.SetValues(entry.OriginalValues);
            entry.State = entry.State == EntityState.Added ? EntityState.Detached : EntityState.Unchanged;
        }

        user.CurrentValues.SetValues(values);
        foreach (var property in user.Properties.Where(p => !p.Metadata.IsPrimaryKey()))
            property.IsModified = !Equals(property.CurrentValue, property.OriginalValue);
        if (state == EntityState.Detached) user.State = state;
    }

    // What an external account gave the app (a refresh token opens that account). Identity can remove only a token it is given the
    // name of, and the app may have a token class of its own.
    private async Task RemoveTokensAsync(DbContext db, Guid userId)
    {
        var type = db.Model.GetEntityTypes().Select(t => t.ClrType).FirstOrDefault(typeof(IdentityUserToken<Guid>).IsAssignableFrom);
        if (type is null) return;
        var tokens = (IQueryable<IdentityUserToken<Guid>>)typeof(DbContext).GetMethod(nameof(DbContext.Set), [])!.MakeGenericMethod(type).Invoke(db, null)!;
        db.RemoveRange(await tokens.Where(t => t.UserId == userId).ToListAsync(CancellationToken));
    }

    private async Task<IdentityResult> AnonymizeAsync(TUser user)
    {
        // No way to sign in, no personal data, open sessions end at their next check.
        user.UserName = user.Email = $"deleted-{user.Id:N}@deleted.invalid";
        user.EmailConfirmed = false;
        user.PasswordHash = null;
        user.PhoneNumber = null;
        user.PhoneNumberConfirmed = false;
        user.TwoFactorEnabled = false;
        user.DeletedAt ??= time.GetUtcNow().UtcDateTime;
        user.Anonymize();
        var result = await UpdateSecurityStampAsync(user);

        // Then what hangs off the user.
        if (result.Succeeded && SupportsUserRole)
            result = await RemoveFromRolesAsync(user, await GetRolesAsync(user));
        if (result.Succeeded && SupportsUserClaim)
            result = await RemoveClaimsAsync(user, await GetClaimsAsync(user));
        return result.Succeeded ? await this.RemoveWaysInAsync(user) : result;
    }
}
