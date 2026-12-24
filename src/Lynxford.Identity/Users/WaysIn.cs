using Microsoft.AspNetCore.Identity;

namespace Lynxford.Identity;

// Everything besides the password that opens an account. One list for a deleted user and for an account its real owner takes
// over: a way in forgotten in either is a stranger's.
internal static class WaysIn
{
    public static async Task<IdentityResult> RemoveWaysInAsync<TUser>(this UserManager<TUser> users, TUser user) where TUser : LynxfordUser
    {
        var result = IdentityResult.Success;
        if (users.SupportsUserLogin)
            foreach (var login in await users.GetLoginsAsync(user))
                if (!(result = await users.RemoveLoginAsync(user, login.LoginProvider, login.ProviderKey)).Succeeded)
                    return result;
        // The store always says it supports passkeys; their table exists only from schema version 3.
        if (users.SupportsUserPasskey && users.Options.Stores.SchemaVersion >= IdentitySchemaVersions.Version3)
            foreach (var passkey in await users.GetPasskeysAsync(user))
                if (!(result = await users.RemovePasskeyAsync(user, passkey.CredentialId)).Succeeded)
                    return result;
        if (users.SupportsUserAuthenticatorKey && !(result = await users.ResetAuthenticatorKeyAsync(user)).Succeeded)
            return result;
        if (users.SupportsUserTwoFactorRecoveryCodes)
            await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 0);
        return result;
    }
}
