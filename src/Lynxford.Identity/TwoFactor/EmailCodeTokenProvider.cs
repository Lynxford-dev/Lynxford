using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Identity;

// HMAC over (user, purpose, 5-minute window), keyed by the security stamp. The current and two previous windows count,
// so a code lives 10 to 15 minutes. Guessing is capped by lockout: TwoFactorSignInAsync counts every miss.
internal sealed class EmailCodeTokenProvider<TUser>(IServiceProvider services) : IUserTwoFactorTokenProvider<TUser>
    where TUser : LynxfordUser
{
    private const long WindowSeconds = 300;
    private readonly TimeProvider time = services.GetService<TimeProvider>() ?? TimeProvider.System;

    // Identity skips two-factor for a user with no provider able to make a code: a user whose only factor is emailed
    // codes would sign in with the password alone.
    public Task<bool> CanGenerateTwoFactorTokenAsync(UserManager<TUser> manager, TUser user) =>
        manager.IsEmailConfirmedAsync(user);

    public async Task<string> GenerateAsync(string purpose, UserManager<TUser> manager, TUser user) =>
        Code(await manager.GetSecurityStampAsync(user), user.Id, purpose, Window(0));

    public async Task<bool> ValidateAsync(string purpose, string token, UserManager<TUser> manager, TUser user)
    {
        var digits = Encoding.ASCII.GetBytes(new string(token.Where(char.IsAsciiDigit).ToArray()));
        if (digits.Length != 6)
            return false;

        var stamp = await manager.GetSecurityStampAsync(user);
        var match = false;
        for (var back = 0; back <= 2; back++)
            match |= CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(Code(stamp, user.Id, purpose, Window(back))), digits);
        return match;
    }

    private long Window(int back) => time.GetUtcNow().ToUnixTimeSeconds() / WindowSeconds - back;

    private static string Code(string? stamp, Guid userId, string purpose, long window)
    {
        var hash = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(stamp ?? ""), Encoding.UTF8.GetBytes($"{userId}|{purpose}|{window}"));
        return (BinaryPrimitives.ReadUInt32BigEndian(hash) % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }
}
