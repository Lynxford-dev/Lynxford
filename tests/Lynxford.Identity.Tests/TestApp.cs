using EntityFramework.Exceptions.SqlServer;
using Lynxford.Data;
using Lynxford.Data.Tests;
using Lynxford.Identity.Tests.Model;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Identity.Tests;

// An app's services as Program.cs would register them, on a fresh SQL Server database.
internal static class TestApp
{
    public static Task<ServiceProvider> CreateAsync(Guid? userId = null, Action<IServiceCollection>? configure = null) =>
        CreateAsync<TestDbContext>(userId, configure);

    public static async Task<ServiceProvider> CreateAsync<TContext>(
        Guid? userId = null, Action<IServiceCollection>? configure = null)
        where TContext : TestDbContext
    {
        var connectionString = await SqlServer.NewDatabaseAsync();
        var services = new ServiceCollection()
            .AddLogging()
            .AddScoped<ICurrentUserId<Guid>>(_ => new FixedUser(userId))
            .AddDbContext<TContext>((sp, o) =>
                o.UseSqlServer(connectionString).UseExceptionProcessor().UseLynxford<Guid>(sp));
        services.AddIdentity<TestUser, IdentityRole<Guid>>().AddEntityFrameworkStores<TContext>().AddLynxford<TestUser>();
        configure?.Invoke(services);

        var provider = services.BuildServiceProvider(validateScopes: true);
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TContext>().Database.EnsureCreatedAsync();
        return provider;
    }

    // Sign-in writes a cookie, so it needs a request to write it on.
    public static SignInManager<TestUser> SignIn(IServiceProvider scope)
    {
        var signIn = scope.GetRequiredService<SignInManager<TestUser>>();
        signIn.Context = new DefaultHttpContext { RequestServices = scope };
        return signIn;
    }

    // The next request of the same browser: the cookies the last response set, sent back.
    public static SignInManager<TestUser> NextRequest(IServiceProvider scope, SignInManager<TestUser> previous)
    {
        var next = new DefaultHttpContext { RequestServices = scope };
        next.Request.Headers.Cookie = string.Join("; ",
            previous.Context.Response.Headers.SetCookie.Select(c => c!.Split(';')[0]));
        previous.Context = next;
        return previous;
    }

    // A request as the server sees one: its own scope, carrying the cookies the previous response set, and signed in as
    // whoever they say. A scope caches its authentication handlers with its first request, so one scope is one request.
    public static async Task<(AsyncServiceScope Scope, SignInManager<TestUser> SignIn)> RequestAsync(
        IServiceProvider app, HttpContext? previous = null)
    {
        var scope = app.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
        var signIn = SignIn(scope.ServiceProvider);
        if (previous is not null)
        {
            signIn.Context.Request.Headers.Cookie = string.Join("; ",
                previous.Response.Headers.SetCookie.Select(c => c!.Split(';')[0]));
            if ((await signIn.Context.AuthenticateAsync(IdentityConstants.ApplicationScheme)).Principal is { } session)
                signIn.Context.User = session;
        }
        return (scope, signIn);
    }

    public static async Task<TestUser> AddUserAsync(IServiceProvider scope, string password = Password)
    {
        var user = new TestUser { UserName = $"{Guid.NewGuid():N}@example.com" };
        var created = await scope.GetRequiredService<UserManager<TestUser>>().CreateAsync(user, password);
        Assert.True(created.Succeeded);
        return user;
    }

    public const string Password = "Correct-horse-1";

    private sealed class FixedUser(Guid? userId) : ICurrentUserId<Guid>
    {
        public ValueTask<Guid?> GetAsync(CancellationToken ct) => ValueTask.FromResult(userId);
    }
}
