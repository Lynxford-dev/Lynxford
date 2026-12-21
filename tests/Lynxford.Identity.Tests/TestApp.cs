using EntityFramework.Exceptions.SqlServer;
using Lynxford.Data;
using Lynxford.Data.Tests;
using Lynxford.Identity.Tests.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Identity.Tests;

// An app's services as Program.cs would register them, on a fresh SQL Server database.
internal static class TestApp
{
    public static async Task<ServiceProvider> CreateAsync(Guid? userId = null)
    {
        var connectionString = await SqlServer.NewDatabaseAsync();
        var services = new ServiceCollection()
            .AddLogging()
            .AddScoped<ICurrentUserId<Guid>>(_ => new FixedUser(userId))
            .AddDbContext<TestDbContext>((sp, o) =>
                o.UseSqlServer(connectionString).UseExceptionProcessor().UseLynxford<Guid>(sp));
        services.AddIdentityCore<TestUser>().AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<TestDbContext>();

        var provider = services.BuildServiceProvider(validateScopes: true);
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TestDbContext>().Database.EnsureCreatedAsync();
        return provider;
    }

    private sealed class FixedUser(Guid? userId) : ICurrentUserId<Guid>
    {
        public ValueTask<Guid?> GetAsync(CancellationToken ct) => ValueTask.FromResult(userId);
    }
}
