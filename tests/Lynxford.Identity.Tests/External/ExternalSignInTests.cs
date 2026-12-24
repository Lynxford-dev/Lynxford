using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Lynxford.Identity.Tests.Model;

namespace Lynxford.Identity.Tests.External;

public class ExternalSignInTests
{
    private static readonly Func<string, ClaimsPrincipal, TestUser> NewUser =
        (_, google) => new TestUser { FirstName = google.FindFirstValue(ClaimTypes.GivenName) };

    [Fact]
    public async Task A_first_sign_in_with_a_verified_email_creates_a_confirmed_account_and_signs_in()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var signIn = TestApp.SignIn(scope.ServiceProvider);

        var outcome = await signIn.ExternalSignInAsync(Google("sub-1", "olena@example.com"), NewUser);

        var user = await signIn.UserManager.FindByLoginAsync("Google", "sub-1");
        Assert.Equal(ExternalSignInOutcome.SignedIn, outcome);
        Assert.Equal("olena@example.com", user?.Email);
        Assert.True(user?.EmailConfirmed);
        Assert.Equal("Olena", user?.FirstName);
        Assert.Contains(signIn.Context.Response.Headers.SetCookie, c => c!.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_account_is_found_by_the_providers_id_even_after_the_email_changed_there()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var signIn = TestApp.SignIn(scope.ServiceProvider);
        await signIn.ExternalSignInAsync(Google("sub-1", "olena@example.com"), NewUser);

        var outcome = await signIn.ExternalSignInAsync(Google("sub-1", "olena.new@example.com"), NewUser);

        Assert.Equal(ExternalSignInOutcome.SignedIn, outcome);
        Assert.Null(await signIn.UserManager.FindByEmailAsync("olena.new@example.com"));
    }

    [Fact]
    public async Task An_email_the_provider_does_not_vouch_for_creates_nothing()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var signIn = TestApp.SignIn(scope.ServiceProvider);

        var outcome = await signIn.ExternalSignInAsync(Google("sub-1", "olena@example.com", verified: false), NewUser);

        Assert.Equal(ExternalSignInOutcome.EmailNotVerified, outcome);
        Assert.Null(await signIn.UserManager.FindByEmailAsync("olena@example.com"));
    }

    [Fact]
    public async Task A_confirmed_account_with_that_email_is_not_linked_without_its_owner()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var signIn = TestApp.SignIn(scope.ServiceProvider);
        var owner = await AddAccountAsync(signIn.UserManager, confirmed: true);

        var outcome = await signIn.ExternalSignInAsync(Google("sub-1", owner.Email!), NewUser);

        Assert.Equal(ExternalSignInOutcome.SignInToLink, outcome);
        Assert.Empty(await signIn.UserManager.GetLoginsAsync(owner));
    }

    [Fact]
    public async Task An_unconfirmed_account_with_that_email_is_taken_over_without_its_password()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var signIn = TestApp.SignIn(scope.ServiceProvider);
        var squatted = await AddAccountAsync(signIn.UserManager, confirmed: false);

        var outcome = await signIn.ExternalSignInAsync(Google("sub-1", squatted.Email!), NewUser);

        Assert.Equal(ExternalSignInOutcome.SignedIn, outcome);
        Assert.False(await signIn.UserManager.HasPasswordAsync(squatted));
        Assert.True(squatted.EmailConfirmed);
        Assert.Single(await signIn.UserManager.GetLoginsAsync(squatted));
    }

    [Fact]
    public async Task Nothing_a_stranger_added_to_an_account_taken_over_opens_it()
    {
        await using var app = await TestApp.CreateAsync();
        await using (var before = app.CreateAsyncScope())
        {
            var users = before.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
            var squatted = await AddAccountAsync(users, confirmed: false);
            Assert.True((await users.AddLoginAsync(squatted, new UserLoginInfo("Google", "stranger", "Google"))).Succeeded);
            await users.SetPhoneNumberAsync(squatted, "+380000000000");
            await users.SetTwoFactorEnabledAsync(squatted, true);
        }

        await using (var owner = app.CreateAsyncScope())
            Assert.Equal(ExternalSignInOutcome.SignedIn,
                await TestApp.SignIn(owner.ServiceProvider).ExternalSignInAsync(Google("owner", "olena@example.com"), NewUser));

        await using var after = app.CreateAsyncScope();
        var now = after.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        Assert.Null(await now.FindByLoginAsync("Google", "stranger"));
        var taken = (await now.FindByLoginAsync("Google", "owner"))!;
        Assert.Equal((false, null), (taken.TwoFactorEnabled, taken.PhoneNumber));
    }

    [Fact]
    public async Task The_app_corrects_what_a_stranger_typed_into_an_account_taken_over()
    {
        await using var app = await TestApp.CreateAsync();
        await using (var scope = app.CreateAsyncScope())
        {
            var signIn = TestApp.SignIn(scope.ServiceProvider);
            var squatted = await AddAccountAsync(signIn.UserManager, confirmed: false);
            squatted.FirstName = "Stranger";
            await signIn.UserManager.UpdateAsync(squatted);

            await signIn.ExternalSignInAsync(Google("sub-1", squatted.Email!), NewUser,
                takenOver: (user, google) => user.FirstName = google.FindFirstValue(ClaimTypes.GivenName));
        }

        await using var fresh = app.CreateAsyncScope();
        var stored = await fresh.ServiceProvider.GetRequiredService<UserManager<TestUser>>().FindByLoginAsync("Google", "sub-1");
        Assert.Equal("Olena", stored?.FirstName);
    }

    [Fact]
    public async Task A_blocked_user_with_a_linked_login_is_not_allowed()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var signIn = TestApp.SignIn(scope.ServiceProvider);
        await signIn.ExternalSignInAsync(Google("sub-1", "olena@example.com"), NewUser);
        var user = (await signIn.UserManager.FindByLoginAsync("Google", "sub-1"))!;
        user.BlockedAt = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        await signIn.UserManager.UpdateAsync(user);

        var outcome = await TestApp.SignIn(scope.ServiceProvider).ExternalSignInAsync(Google("sub-1", "olena@example.com"), NewUser);

        Assert.Equal(ExternalSignInOutcome.NotAllowed, outcome);
    }

    private static ExternalLoginInfo Google(string sub, string email, bool verified = true)
    {
        var claims = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, sub), new Claim(ClaimTypes.Email, email),
                new Claim("email_verified", verified ? "true" : "false"), new Claim(ClaimTypes.GivenName, "Olena"),
            ], "Google");
        return new ExternalLoginInfo(new ClaimsPrincipal(claims), "Google", sub, "Google");
    }

    private static async Task<TestUser> AddAccountAsync(UserManager<TestUser> users, bool confirmed)
    {
        var user = new TestUser { UserName = "olena@example.com", Email = "olena@example.com", EmailConfirmed = confirmed };
        Assert.True((await users.CreateAsync(user, TestApp.Password)).Succeeded);
        return user;
    }
}
