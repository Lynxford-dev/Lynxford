using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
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
        // store is generic over the app's types, so its two members are reached by name.
        var autoSave = Store.GetType().GetProperty(nameof(UserStore<IdentityUser>.AutoSaveChanges));
        var context = Store.GetType().GetProperty(nameof(UserStore<IdentityUser>.Context))?.GetValue(Store);
        if (autoSave is null || context is not DbContext db)
            return await AnonymizeAsync(user);

        var before = autoSave.GetValue(Store);
        var stamp = user.ConcurrencyStamp;
        autoSave.SetValue(Store, false);
        try
        {
            var result = await AnonymizeAsync(user);
            if (!result.Succeeded)
                return result;
            // Every step gave the user a new stamp; the save must look for the one the row still has.
            db.Entry(user).Property(u => u.ConcurrencyStamp).OriginalValue = stamp;
            await db.SaveChangesAsync(CancellationToken);
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            return IdentityResult.Failed(ErrorDescriber.ConcurrencyFailure());
        }
        finally
        {
            autoSave.SetValue(Store, before);
        }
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
        if (result.Succeeded && SupportsUserLogin)
            foreach (var login in await GetLoginsAsync(user))
                if (!(result = await RemoveLoginAsync(user, login.LoginProvider, login.ProviderKey)).Succeeded)
                    return result;
        if (result.Succeeded && SupportsUserRole)
            result = await RemoveFromRolesAsync(user, await GetRolesAsync(user));
        if (result.Succeeded && SupportsUserClaim)
            result = await RemoveClaimsAsync(user, await GetClaimsAsync(user));
        // The store always says it supports passkeys; their table exists only from schema version 3.
        if (result.Succeeded && SupportsUserPasskey && Options.Stores.SchemaVersion >= IdentitySchemaVersions.Version3)
            foreach (var passkey in await GetPasskeysAsync(user))
                if (!(result = await RemovePasskeyAsync(user, passkey.CredentialId)).Succeeded)
                    return result;
        if (result.Succeeded && SupportsUserAuthenticatorKey)
            result = await ResetAuthenticatorKeyAsync(user);
        if (result.Succeeded && SupportsUserTwoFactorRecoveryCodes)
            await GenerateNewTwoFactorRecoveryCodesAsync(user, 0);
        return result;
    }
}
