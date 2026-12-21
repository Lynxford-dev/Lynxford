using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Lynxford.Identity.Tests.Model;

namespace Lynxford.Identity.Tests.TwoFactor;

public class TwoFactorTests
{
    private const string EmailCode = LynxfordTokenProviders.EmailCode;

    [Fact]
    public async Task A_user_whose_only_second_factor_is_emailed_codes_is_asked_for_a_code()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await AddTwoFactorUserAsync(scope.ServiceProvider);

        var result = await TestApp.SignIn(scope.ServiceProvider).PasswordSignInAsync(user.UserName!, TestApp.Password, false, false);

        Assert.True(result.RequiresTwoFactor);
    }

    [Fact]
    public async Task The_emailed_code_completes_the_sign_in()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await AddTwoFactorUserAsync(scope.ServiceProvider);
        var signIn = TestApp.SignIn(scope.ServiceProvider);
        await signIn.PasswordSignInAsync(user.UserName!, TestApp.Password, false, false);
        var code = await signIn.UserManager.GenerateTwoFactorTokenAsync(user, EmailCode);

        var result = await TestApp.NextRequest(scope.ServiceProvider, signIn).TwoFactorSignInAsync(EmailCode, code, false, false);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task A_code_lives_ten_to_fifteen_minutes()
    {
        var time = new FixedTime();
        await using var app = await TestApp.CreateAsync(configure: s => s.AddSingleton<TimeProvider>(time));
        await using var scope = app.CreateAsyncScope();
        var user = await AddTwoFactorUserAsync(scope.ServiceProvider);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var code = await users.GenerateTwoFactorTokenAsync(user, EmailCode);

        time.Now += TimeSpan.FromMinutes(14);
        Assert.True(await users.VerifyTwoFactorTokenAsync(user, EmailCode, code));

        time.Now += TimeSpan.FromMinutes(1);
        Assert.False(await users.VerifyTwoFactorTokenAsync(user, EmailCode, code));
    }

    [Fact]
    public async Task A_new_security_stamp_kills_every_code_already_sent()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await AddTwoFactorUserAsync(scope.ServiceProvider);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var code = await users.GenerateTwoFactorTokenAsync(user, EmailCode);

        await users.UpdateSecurityStampAsync(user);

        Assert.False(await users.VerifyTwoFactorTokenAsync(user, EmailCode, code));
    }

    [Fact]
    public async Task A_role_that_needs_two_factor_is_left_out_of_a_session_without_it()
    {
        await using var app = await TestApp.CreateAsync(configure: s =>
            s.Configure<LynxfordIdentityOptions>(o => o.RolesThatNeedTwoFactor.Add(LynxfordRoles.Admin)));
        await using var scope = app.CreateAsyncScope();
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        await users.AddToRoleAsync(user, LynxfordRoles.Admin);
        var signIn = TestApp.SignIn(scope.ServiceProvider);

        var without = await signIn.CreateUserPrincipalAsync(user);
        await users.SetTwoFactorEnabledAsync(user, true);
        var with = await signIn.CreateUserPrincipalAsync(user);

        Assert.False(without.IsInRole(LynxfordRoles.Admin));
        Assert.False(without.HasClaim(LynxfordClaims.TwoFactor, "true"));
        Assert.True(with.IsInRole(LynxfordRoles.Admin));
        Assert.True(with.HasClaim(LynxfordClaims.TwoFactor, "true"));
    }

    [Fact]
    public async Task Without_the_setting_a_role_counts_without_two_factor()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        await scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>().AddToRoleAsync(user, LynxfordRoles.Admin);

        var session = await TestApp.SignIn(scope.ServiceProvider).CreateUserPrincipalAsync(user);

        Assert.True(session.IsInRole(LynxfordRoles.Admin));
    }

    private static async Task<TestUser> AddTwoFactorUserAsync(IServiceProvider scope)
    {
        var user = await TestApp.AddUserAsync(scope);
        var users = scope.GetRequiredService<UserManager<TestUser>>();
        user.Email = user.UserName;
        user.EmailConfirmed = true;
        await users.UpdateAsync(user);
        await users.SetTwoFactorEnabledAsync(user, true);
        return user;
    }
}
