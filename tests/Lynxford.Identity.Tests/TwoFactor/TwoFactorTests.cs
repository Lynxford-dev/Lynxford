using System.Security.Claims;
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
        user.Email = user.UserName;
        user.EmailConfirmed = true;
        await users.SetTwoFactorEnabledAsync(user, true);
        var with = await signIn.CreateUserPrincipalAsync(user);

        Assert.False(without.IsInRole(LynxfordRoles.Admin));
        Assert.False(without.HasClaim(LynxfordClaims.TwoFactor, "true"));
        Assert.True(with.IsInRole(LynxfordRoles.Admin));
        Assert.True(with.HasClaim(LynxfordClaims.TwoFactor, "true"));
    }

    [Fact]
    public async Task A_role_left_out_takes_the_claims_it_brought_with_it()
    {
        await using var app = await TestApp.CreateAsync(configure: s =>
            s.Configure<LynxfordIdentityOptions>(o => o.RolesThatNeedTwoFactor.Add(LynxfordRoles.Admin)));
        await using var scope = app.CreateAsyncScope();
        var signIn = TestApp.SignIn(scope.ServiceProvider);
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        await AddAdminClaimAsync(scope.ServiceProvider, new Claim("permission", "users.delete"));
        await AddAdminClaimAsync(scope.ServiceProvider, new Claim("permission", "users.read"));
        await signIn.UserManager.AddToRoleAsync(user, LynxfordRoles.Admin);
        await signIn.UserManager.AddClaimAsync(user, new Claim("permission", "users.read"));

        var session = await signIn.CreateUserPrincipalAsync(user);

        Assert.False(session.HasClaim("permission", "users.delete"));
        Assert.True(session.HasClaim("permission", "users.read"));
    }

    [Fact]
    public async Task Two_factor_with_no_way_to_get_a_code_does_not_count()
    {
        await using var app = await TestApp.CreateAsync(configure: s =>
            s.Configure<LynxfordIdentityOptions>(o => o.RolesThatNeedTwoFactor.Add(LynxfordRoles.Admin)));
        await using var scope = app.CreateAsyncScope();
        var signIn = TestApp.SignIn(scope.ServiceProvider);
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        await signIn.UserManager.AddToRoleAsync(user, LynxfordRoles.Admin);
        await signIn.UserManager.SetTwoFactorEnabledAsync(user, true);

        Assert.False((await signIn.CreateUserPrincipalAsync(user)).IsInRole(LynxfordRoles.Admin));
    }

    [Fact]
    public async Task Wrong_codes_for_a_purpose_of_the_apps_own_lock_the_account_too()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await AddTwoFactorUserAsync(scope.ServiceProvider);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var code = await users.GenerateUserTokenAsync(user, EmailCode, "confirm");
        for (var i = 0; i < users.Options.Lockout.MaxFailedAccessAttempts; i++)
            await users.VerifyUserTokenAsync(user, EmailCode, "confirm", "wrong");

        Assert.False(await users.VerifyUserTokenAsync(user, EmailCode, "confirm", code));
    }

    [Fact]
    public async Task Skipping_two_factor_signs_in_with_the_password_alone()
    {
        await using var app = await TestApp.CreateAsync(configure: s =>
            s.Configure<LynxfordIdentityOptions>(o => o.SkipTwoFactor = true));
        await using var scope = app.CreateAsyncScope();
        var user = await AddTwoFactorUserAsync(scope.ServiceProvider);

        var result = await TestApp.SignIn(scope.ServiceProvider).PasswordSignInAsync(user.UserName!, TestApp.Password, false, false);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Skipping_two_factor_lets_a_role_that_needs_it_count()
    {
        await using var app = await TestApp.CreateAsync(configure: s => s.Configure<LynxfordIdentityOptions>(o =>
        {
            o.RolesThatNeedTwoFactor.Add(LynxfordRoles.Admin);
            o.SkipTwoFactor = true;
        }));
        await using var scope = app.CreateAsyncScope();
        var signIn = TestApp.SignIn(scope.ServiceProvider);
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        await signIn.UserManager.AddToRoleAsync(user, LynxfordRoles.Admin);

        var session = await signIn.CreateUserPrincipalAsync(user);

        Assert.True(session.IsInRole(LynxfordRoles.Admin));
        Assert.True(session.HasClaim(LynxfordClaims.TwoFactor, "true"));
    }

    private static async Task AddAdminClaimAsync(IServiceProvider scope, Claim claim)
    {
        var roles = scope.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        await roles.AddClaimAsync((await roles.FindByNameAsync(LynxfordRoles.Admin))!, claim);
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
