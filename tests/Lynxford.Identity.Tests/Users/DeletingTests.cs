using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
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

    [Fact]
    public async Task Deleting_is_one_save_together_with_the_apps_own_changes()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var db = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        var user = await AddFullUserAsync(users);
        var saves = 0;
        db.SavedChanges += (_, _) => saves++;

        db.Roles.Add(new IdentityRole<Guid>("AppsOwnRow") { Id = Guid.NewGuid() });
        Assert.True((await users.DeleteAsync(user)).Succeeded);

        Assert.Equal(1, saves);
        Assert.True(await db.Roles.AsNoTracking().AnyAsync(r => r.Name == "AppsOwnRow"));
        // The store saves by itself again.
        Assert.True((await users.CreateAsync(new TestUser { UserName = "next@example.com" }, TestApp.Password)).Succeeded);
        Assert.Equal(2, saves);
    }

    [Fact]
    public async Task A_deletion_that_fails_changes_nothing()
    {
        await using var app = await TestApp.CreateAsync();
        Guid id;
        await using (var scope = app.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
            var user = await AddFullUserAsync(users);
            id = user.Id;
            // The app's own row breaks the save: this role name is taken.
            scope.ServiceProvider.GetRequiredService<TestDbContext>().Roles
                .Add(new IdentityRole<Guid>("Copy") { Id = Guid.NewGuid(), NormalizedName = "ADMIN" });

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => users.DeleteAsync(user));
        }

        await using (var scope = app.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
            var kept = await users.FindByLoginAsync(Google.LoginProvider, Google.ProviderKey);

            Assert.Equal(id, kept?.Id);
            Assert.Equal("olena@example.com", kept?.Email);
            Assert.Null(kept?.DeletedAt);
        }
    }

    [Fact]
    public async Task Deleting_a_user_someone_changed_meanwhile_is_a_concurrency_failure()
    {
        await using var app = await TestApp.CreateAsync();
        await using var mine = app.CreateAsyncScope();
        await using var theirs = app.CreateAsyncScope();
        var users = mine.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var user = await AddFullUserAsync(users);
        var others = theirs.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        await others.SetPhoneNumberAsync((await others.FindByIdAsync(user.Id.ToString()))!, "+380670000000");

        var result = await users.DeleteAsync(user);

        Assert.Equal("ConcurrencyFailure", Assert.Single(result.Errors).Code);
    }

    [Fact]
    public async Task After_a_refused_deletion_the_next_save_deletes_nothing()
    {
        await using var app = await TestApp.CreateAsync(configure: s => s.AddScoped<IUserValidator<TestUser>, KeepsUsers>());
        await using var scope = app.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var db = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        var user = await AddFullUserAsync(users);
        user.FirstName = "Olha";
        db.Roles.Add(new IdentityRole<Guid>("AppsOwnRow") { Id = Guid.NewGuid() });

        Assert.False((await users.DeleteAsync(user)).Succeeded);
        await db.SaveChangesAsync();

        // What the app itself had changed is saved, and nothing of the deletion.
        Assert.True(await db.Roles.AsNoTracking().AnyAsync(r => r.Name == "AppsOwnRow"));
        await AssertWholeAsync(app, user.Id, "Olha");
    }

    [Fact]
    public async Task After_a_deletion_whose_save_failed_the_next_save_deletes_nothing()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var db = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        var user = await AddFullUserAsync(users);
        var taken = db.Roles.Add(new IdentityRole<Guid>("Copy") { Id = Guid.NewGuid(), NormalizedName = "ADMIN" });
        await Assert.ThrowsAnyAsync<DbUpdateException>(() => users.DeleteAsync(user));

        taken.State = EntityState.Detached;
        await db.SaveChangesAsync();

        await AssertWholeAsync(app, user.Id, "Olena");
    }

    [Fact]
    public async Task The_tokens_of_an_external_account_go_with_the_user()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var user = await AddFullUserAsync(users);
        await users.SetAuthenticationTokenAsync(user, "Google", "refresh_token", "secret");

        Assert.True((await users.DeleteAsync(user)).Succeeded);

        Assert.Null(await users.GetAuthenticationTokenAsync(user, "Google", "refresh_token"));
    }

    private static async Task AssertWholeAsync(IServiceProvider app, Guid id, string firstName)
    {
        await using var scope = app.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var kept = (await users.FindByIdAsync(id.ToString()))!;
        Assert.Equal(("olena@example.com", firstName, null), (kept.Email, kept.FirstName, kept.DeletedAt));
        Assert.True(await users.CheckPasswordAsync(kept, TestApp.Password));
        Assert.Single(await users.GetLoginsAsync(kept));
        Assert.Single(await users.GetRolesAsync(kept));
        Assert.Single(await users.GetClaimsAsync(kept));
    }

    private sealed class KeepsUsers : IUserValidator<TestUser>
    {
        public Task<IdentityResult> ValidateAsync(UserManager<TestUser> manager, TestUser user) => Task.FromResult(user.DeletedAt is null
            ? IdentityResult.Success
            : IdentityResult.Failed(new IdentityError { Code = "HasOrders" }));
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
