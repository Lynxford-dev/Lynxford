using Lynxford.Identity.Tests.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Identity.Tests.Roles;

public class RoleSeedingTests
{
    [Fact]
    public async Task The_platform_role_and_the_apps_own_roles_are_in_the_database()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var roles = await scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>().Roles
            .OrderBy(r => r.Name).ToListAsync();

        Assert.Equal(["Admin", "Support"], roles.Select(r => r.Name));
        Assert.Equal(["ADMIN", "SUPPORT"], roles.Select(r => r.NormalizedName));
    }

    [Fact]
    public async Task A_role_has_the_same_id_in_every_build_and_every_app()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var admin = await scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>()
            .FindByNameAsync(LynxfordRoles.Admin);

        // Changing how the id is made would make every app's next migration rewrite its roles.
        Assert.Equal(Guid.Parse("b024c2c1-d93c-7bbc-6a86-d77f5dace401"), admin?.Id);
    }

    [Fact]
    public async Task A_user_is_given_a_platform_role_by_its_name()
    {
        await using var app = await TestApp.CreateAsync();
        await using var scope = app.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var user = new TestUser { UserName = "admin@example.com" };
        await users.CreateAsync(user);

        var added = await users.AddToRoleAsync(user, LynxfordRoles.Admin);

        Assert.True(added.Succeeded);
        Assert.True(await users.IsInRoleAsync(user, LynxfordRoles.Admin));
    }
}
