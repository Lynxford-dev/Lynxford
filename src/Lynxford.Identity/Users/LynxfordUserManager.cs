using Microsoft.AspNetCore.Identity;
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

        // First, in one save: no way to sign in, no personal data, open sessions end at their next check.
        user.UserName = user.Email = $"deleted-{user.Id:N}@deleted.invalid";
        user.EmailConfirmed = false;
        user.PasswordHash = null;
        user.PhoneNumber = null;
        user.PhoneNumberConfirmed = false;
        user.TwoFactorEnabled = false;
        user.DeletedAt ??= time.GetUtcNow().UtcDateTime;
        user.Anonymize();
        var result = await UpdateSecurityStampAsync(user);

        // Then what hangs off the user. Each is its own save; a failure here leaves a user who already cannot sign in.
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
