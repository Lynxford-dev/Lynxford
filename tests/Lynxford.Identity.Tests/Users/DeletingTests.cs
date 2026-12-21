using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Lynxford.Identity.Tests.Model;

namespace Lynxford.Identity.Tests.Users;

public class DeletingTests
{
    private static readonly UserLoginInfo Google = new("Google", "google-sub-1", "Google");

    [Fact]
    public async Task Deleting_a_user_keeps_the_row_without_personal_data_or_anything_attached()
    {
        await using var app = await TestApp.CreateAsync();
        Guid id;
        await using (var scope = app.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
            var user = await AddFullUserAsync(users);
            id = user.Id;

            Assert.True((await users.DeleteAsync(user)).Succeeded);
        }

        await using (var scope = app.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
            var deleted = await users.FindByIdAsync(id.ToString());

            Assert.NotNull(deleted);
            Assert.Equal($"deleted-{id:N}@deleted.invalid", deleted.UserName);
            Assert.Equal(deleted.UserName, deleted.Email);
            Assert.Null(deleted.PasswordHash);
            Assert.Null(deleted.PhoneNumber);
            Assert.Null(deleted.FirstName);
            Assert.NotNull(deleted.DeletedAt);
            Assert.Empty(await users.GetRolesAsync(deleted));
            Assert.Empty(await users.GetLoginsAsync(deleted));
            Assert.Empty(await users.GetClaimsAsync(deleted));
        }
    }

    [Fact]
    public async Task The_name_and_the_external_login_of_a_deleted_user_are_free_to_sign_up_with_again()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var old = await AddFullUserAsync(users);
        await users.DeleteAsync(old);

        var again = new TestUser { UserName = "olena@example.com", Email = "olena@example.com" };

        Assert.True((await users.CreateAsync(again, TestApp.Password)).Succeeded);
        Assert.True((await users.AddLoginAsync(again, Google)).Succeeded);
    }

    [Fact]
    public async Task An_open_session_of_a_deleted_user_fails_its_next_check()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var user = await TestApp.AddUserAsync(scope.ServiceProvider);
        var signIn = TestApp.SignIn(scope.ServiceProvider);
        var session = await signIn.CreateUserPrincipalAsync(user);

        await scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>().DeleteAsync(user);

        Assert.Null(await signIn.ValidateSecurityStampAsync(session));
    }

    [Fact]
    public async Task Deleting_works_on_the_schema_with_passkeys()
    {
        await using var app = await TestApp.CreateAsync<PasskeyDbContext>(configure: s =>
            s.Configure<IdentityOptions>(o => o.Stores.SchemaVersion = IdentitySchemaVersions.Version3));
        await using var scope = app.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var user = await AddFullUserAsync(users);

        Assert.True((await users.DeleteAsync(user)).Succeeded);
        Assert.Empty(await users.GetPasskeysAsync(user));
    }

    private static async Task<TestUser> AddFullUserAsync(UserManager<TestUser> users)
    {
        var user = new TestUser
        {
            UserName = "olena@example.com", Email = "olena@example.com", PhoneNumber = "+380501234567", FirstName = "Olena",
        };
        Assert.True((await users.CreateAsync(user, TestApp.Password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, LynxfordRoles.Admin)).Succeeded);
        Assert.True((await users.AddLoginAsync(user, Google)).Succeeded);
        Assert.True((await users.AddClaimAsync(user, new Claim("nickname", "Olenka"))).Succeeded);
        return user;
    }
}
