using Lynxford.Identity.Tests.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Identity.Tests.Users;

public class LynxfordUserTests
{
    [Fact]
    public async Task Creating_a_user_stamps_when_and_by_whom()
    {
        var admin = Guid.NewGuid();
        await using var app = await TestApp.CreateAsync(admin);
        await using var scope = app.CreateAsyncScope();
        var user = new TestUser { UserName = "new@example.com", FirstName = "Olena" };

        var created = await scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>().CreateAsync(user);

        Assert.True(created.Succeeded);
        Assert.NotEqual(default, user.CreatedAt);
        Assert.Equal(admin, user.CreatedBy);
    }
}
