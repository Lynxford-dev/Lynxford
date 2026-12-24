using Lynxford.Identity.Tests.Model;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Identity.Tests.SignIn;

public class OpenTabsTests
{
    [Fact]
    public async Task A_user_blocked_meanwhile_becomes_nobody_in_an_open_tab()
    {
        await using var app = await AppAsync();
        await using var tab = app.CreateAsyncScope();
        var (user, provider) = await OpenAsync(tab.ServiceProvider);
        var changed = NextStateAsync(provider);

        await using (var admin = app.CreateAsyncScope())
        {
            var users = admin.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
            var found = await users.FindByIdAsync(user.Id.ToString());
            found!.BlockedAt = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
            Assert.True((await users.UpdateAsync(found)).Succeeded);
        }

        await changed.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.False((await provider.GetAuthenticationStateAsync()).User.Identity?.IsAuthenticated ?? false);
    }

    [Fact]
    public async Task A_role_taken_away_ends_the_session()
    {
        await using var app = await AppAsync();
        await using var tab = app.CreateAsyncScope();
        var users = tab.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
        var user = await TestApp.AddUserAsync(tab.ServiceProvider);
        await users.AddToRoleAsync(user, LynxfordRoles.Admin);
        var signIn = TestApp.SignIn(tab.ServiceProvider);
        var session = await signIn.CreateUserPrincipalAsync(user);

        await users.RemoveFromRoleAsync(user, LynxfordRoles.Admin);

        Assert.Null(await signIn.ValidateSecurityStampAsync(session));
    }

    [Fact]
    public async Task A_check_that_breaks_signs_nobody_out()
    {
        await using var app = await AppAsync();
        await using var tab = app.CreateAsyncScope();
        var (_, provider) = await OpenAsync(tab.ServiceProvider);
        var changed = NextStateAsync(provider);

        await tab.ServiceProvider.GetRequiredService<TestDbContext>().Database.ExecuteSqlRawAsync("EXEC sp_rename 'AspNetUsers', 'Gone'");
        await Task.Delay(TimeSpan.FromMilliseconds(600));

        Assert.False(changed.IsCompleted);
    }

    [Fact]
    public async Task A_user_in_order_stays_signed_in()
    {
        await using var app = await AppAsync();
        await using var tab = app.CreateAsyncScope();
        var (_, provider) = await OpenAsync(tab.ServiceProvider);
        var changed = NextStateAsync(provider);

        await Task.Delay(TimeSpan.FromMilliseconds(600));

        Assert.False(changed.IsCompleted);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_check_is_there_whichever_of_the_two_is_registered_first(bool blazorFirst)
    {
        var services = new ServiceCollection();
        if (blazorFirst) services.AddRazorComponents().AddInteractiveServerComponents();
        services.AddIdentity<TestUser, IdentityRole<Guid>>().AddLynxford<TestUser>();
        if (!blazorFirst) services.AddRazorComponents().AddInteractiveServerComponents();

        Assert.True(Registered(services).IsSubclassOf(typeof(RevalidatingServerAuthenticationStateProvider)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_provider_of_the_apps_own_stays(bool ownFirst)
    {
        var services = new ServiceCollection();
        if (ownFirst) services.AddScoped<AuthenticationStateProvider, OwnProvider>();
        services.AddIdentity<TestUser, IdentityRole<Guid>>().AddLynxford<TestUser>();
        if (!ownFirst) services.AddScoped<AuthenticationStateProvider, OwnProvider>();

        Assert.Equal(typeof(OwnProvider), Registered(services));
    }

    private static Type Registered(IServiceCollection services) =>
        services.Last(s => s.ServiceType == typeof(AuthenticationStateProvider)).ImplementationType!;

    private static Task<ServiceProvider> AppAsync() => TestApp.CreateAsync(configure: s =>
        s.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMilliseconds(100)));

    // What a circuit does when the tab opens: hands the provider the user of the request.
    private static async Task<(TestUser User, AuthenticationStateProvider Provider)> OpenAsync(IServiceProvider tab)
    {
        var user = await TestApp.AddUserAsync(tab);
        var principal = await TestApp.SignIn(tab).CreateUserPrincipalAsync(user);
        var provider = tab.GetRequiredService<AuthenticationStateProvider>();
        ((IHostEnvironmentAuthenticationStateProvider)provider).SetAuthenticationState(Task.FromResult(new AuthenticationState(principal)));
        return (user, provider);
    }

    private static Task NextStateAsync(AuthenticationStateProvider provider)
    {
        var next = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        provider.AuthenticationStateChanged += _ => next.TrySetResult();
        return next.Task;
    }

    private sealed class OwnProvider : ServerAuthenticationStateProvider;
}
