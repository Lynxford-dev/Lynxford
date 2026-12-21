using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Lynxford.Identity.Tests.Model;

namespace Lynxford.Identity.Tests.SignIn;

public class SignInTests
{
    [Fact]
    public async Task A_blocked_user_with_the_right_password_is_not_allowed_to_sign_in()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        await BlockAsync(scope.ServiceProvider, user);

        var result = await TestApp.SignIn(scope.ServiceProvider).PasswordSignInAsync(user.UserName!, TestApp.Password, false, false);

        Assert.True(result.IsNotAllowed);
    }

    [Fact]
    public async Task A_blocked_user_signed_in_directly_gets_no_cookie()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        await BlockAsync(scope.ServiceProvider, user);
        var signIn = TestApp.SignIn(scope.ServiceProvider);

        await signIn.SignInAsync(user, isPersistent: false);

        Assert.Equal(0, signIn.Context.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public async Task A_user_who_is_not_blocked_signed_in_directly_gets_a_cookie()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        var signIn = TestApp.SignIn(scope.ServiceProvider);

        await signIn.SignInAsync(user, isPersistent: false);

        Assert.Equal(1, signIn.Context.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public async Task An_open_session_of_a_user_blocked_since_fails_its_next_check()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        var signIn = TestApp.SignIn(scope.ServiceProvider);
        var session = await signIn.CreateUserPrincipalAsync(user);
        Assert.NotNull(await signIn.ValidateSecurityStampAsync(session));

        await BlockAsync(scope.ServiceProvider, user);

        Assert.Null(await signIn.ValidateSecurityStampAsync(session));
    }

    [Fact]
    public async Task Wrong_passwords_lock_the_account_even_when_the_caller_asks_not_to()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        var signIn = TestApp.SignIn(scope.ServiceProvider);
        var attempts = scope.ServiceProvider.GetRequiredService<IOptions<IdentityOptions>>()
            .Value.Lockout.MaxFailedAccessAttempts;

        for (var i = 0; i < attempts; i++)
            await signIn.PasswordSignInAsync(user.UserName!, "Wrong-password-1", false, lockoutOnFailure: false);

        Assert.True(await scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>().IsLockedOutAsync(user));
    }

    [Fact]
    public async Task A_wrong_password_for_a_blocked_account_is_answered_like_any_wrong_password()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        await BlockAsync(scope.ServiceProvider, user);

        var result = await TestApp.SignIn(scope.ServiceProvider).PasswordSignInAsync(user.UserName!, "Wrong-password-1", false, false);

        Assert.Equal(SignInResult.Failed, result);
    }

    [Fact]
    public async Task A_wrong_password_for_a_locked_out_account_is_answered_like_any_wrong_password()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        await scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>().SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);

        var result = await TestApp.SignIn(scope.ServiceProvider).PasswordSignInAsync(user.UserName!, "Wrong-password-1", false, false);

        Assert.Equal(SignInResult.Failed, result);
    }

    [Fact]
    public async Task While_locked_out_even_the_right_password_is_answered_like_a_wrong_one()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        await scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>().SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);

        var result = await TestApp.SignIn(scope.ServiceProvider).PasswordSignInAsync(user.UserName!, TestApp.Password, false, false);

        Assert.Equal(SignInResult.Failed, result);
    }

    [Fact]
    public async Task An_unknown_name_costs_a_password_hash_like_a_real_account()
    {
        var hasher = new CountingHasher();
        await using var app = await TestApp.CreateAsync(configure: s => s.AddSingleton<IPasswordHasher<TestUser>>(hasher));
        await using var scope = app.CreateAsyncScope();

        var result = await TestApp.SignIn(scope.ServiceProvider).PasswordSignInAsync("nobody@example.com", "Any-password-1", false, false);

        Assert.Equal(SignInResult.Failed, result);
        Assert.Equal(1, hasher.Verified);
    }

    private sealed class CountingHasher : PasswordHasher<TestUser>
    {
        public int Verified { get; private set; }

        public override PasswordVerificationResult VerifyHashedPassword(TestUser user, string hashedPassword, string providedPassword)
        {
            Verified++;
            return base.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }

    private static async Task BlockAsync(IServiceProvider scope, TestUser user)
    {
        user.BlockedAt = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        Assert.True((await scope.GetRequiredService<UserManager<TestUser>>().UpdateAsync(user)).Succeeded);
    }
}
