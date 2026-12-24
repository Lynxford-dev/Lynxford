using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Lynxford.Identity.Tests.Model;

namespace Lynxford.Identity.Tests.Impersonation;

public class ImpersonationTests
{
    [Fact]
    public async Task An_admin_working_as_a_user_has_that_users_session_marked_with_the_admin()
    {
        await using var app = await TestApp.CreateAsync();
        var (admin, target) = await AdminAndTargetAsync(app);
        var (start, startSignIn) = await TestApp.RequestAsync(app);
        await using var _ = start;

        var started = await startSignIn.StartImpersonationAsync(admin, target);
        var (next, nextSignIn) = await TestApp.RequestAsync(app, startSignIn.Context);
        await using var __ = next;

        Assert.True(started.IsSuccess);
        Assert.Equal(target.Id.ToString(), nextSignIn.UserManager.GetUserId(nextSignIn.Context.User));
        Assert.Equal(admin.Id, nextSignIn.Context.User.ImpersonatorId());
    }

    [Fact]
    public async Task The_session_names_the_admin_as_the_app_says_or_by_user_name()
    {
        await using var app = await TestApp.CreateAsync();
        var (admin, target) = await AdminAndTargetAsync(app);

        Assert.Equal("Olena K.", await NameAsync("Olena K."));
        Assert.Equal(admin.UserName, await NameAsync(null));

        async Task<string?> NameAsync(string? adminName)
        {
            var (start, startSignIn) = await TestApp.RequestAsync(app);
            await using var _ = start;
            await startSignIn.StartImpersonationAsync(admin, target, adminName);
            var (next, nextSignIn) = await TestApp.RequestAsync(app, startSignIn.Context);
            await using var __ = next;
            return nextSignIn.Context.User.FindFirst(LynxfordClaims.ImpersonatorName)?.Value;
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_admin_blocked_or_signed_out_everywhere_loses_this_session_too(bool blocked)
    {
        await using var app = await TestApp.CreateAsync();
        var (admin, target) = await AdminAndTargetAsync(app);
        var (start, startSignIn) = await TestApp.RequestAsync(app);
        await using var _ = start;
        await startSignIn.StartImpersonationAsync(admin, target);

        await using (var other = app.CreateAsyncScope())
        {
            var users = other.ServiceProvider.GetRequiredService<UserManager<TestUser>>();
            var found = (await users.FindByIdAsync(admin.Id.ToString()))!;
            if (blocked) found.BlockedAt = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
            Assert.True((blocked ? await users.UpdateAsync(found) : await users.UpdateSecurityStampAsync(found)).Succeeded);
        }

        var (next, nextSignIn) = await TestApp.RequestAsync(app, startSignIn.Context);
        await using var __ = next;
        Assert.Null(await nextSignIn.ValidateSecurityStampAsync(nextSignIn.Context.User));
        Assert.False(await nextSignIn.StopImpersonationAsync());
    }

    [Fact]
    public async Task A_refreshed_session_is_still_marked_with_the_admin()
    {
        await using var app = await TestApp.CreateAsync();
        var (admin, target) = await AdminAndTargetAsync(app);
        var (start, startSignIn) = await TestApp.RequestAsync(app);
        await using var _ = start;
        await startSignIn.StartImpersonationAsync(admin, target);
        var (refresh, refreshSignIn) = await TestApp.RequestAsync(app, startSignIn.Context);
        await using var __ = refresh;

        await refreshSignIn.RefreshSignInAsync((await refreshSignIn.UserManager.FindByIdAsync(target.Id.ToString()))!);

        var (next, nextSignIn) = await TestApp.RequestAsync(app, refreshSignIn.Context);
        await using var ___ = next;
        Assert.Equal(admin.Id, nextSignIn.Context.User.ImpersonatorId());
        Assert.True(await nextSignIn.StopImpersonationAsync());
    }

    [Fact]
    public async Task Another_admin_cannot_be_worked_as()
    {
        await using var app = await TestApp.CreateAsync();
        var (admin, target) = await AdminAndTargetAsync(app);
        var (request, signIn) = await TestApp.RequestAsync(app);
        await using var _ = request;
        var otherAdmin = (await signIn.UserManager.FindByIdAsync(target.Id.ToString()))!;
        await signIn.UserManager.AddToRoleAsync(otherAdmin, LynxfordRoles.Admin);

        var started = await signIn.StartImpersonationAsync(admin, otherAdmin);

        Assert.Equal(FailureKind.Forbidden, started.Failure?.Kind);
    }

    [Fact]
    public async Task The_mark_survives_the_periodic_session_rebuild()
    {
        await using var app = await TestApp.CreateAsync();
        var (admin, target) = await AdminAndTargetAsync(app);
        var (start, startSignIn) = await TestApp.RequestAsync(app);
        await using var _ = start;
        await startSignIn.StartImpersonationAsync(admin, target);
        var (next, nextSignIn) = await TestApp.RequestAsync(app, startSignIn.Context);
        await using var __ = next;
        var rebuilt = await nextSignIn.CreateUserPrincipalAsync(target);

        var options = next.ServiceProvider.GetRequiredService<IOptions<SecurityStampValidatorOptions>>().Value;
        await options.OnRefreshingPrincipal!(new SecurityStampRefreshingPrincipalContext
        {
            CurrentPrincipal = nextSignIn.Context.User, NewPrincipal = rebuilt,
        });

        Assert.Equal(admin.Id, rebuilt.ImpersonatorId());
    }

    [Fact]
    public async Task Stopping_signs_the_admin_back_in_as_themselves()
    {
        await using var app = await TestApp.CreateAsync();
        var (admin, target) = await AdminAndTargetAsync(app);
        var (start, startSignIn) = await TestApp.RequestAsync(app);
        await using var _ = start;
        await startSignIn.StartImpersonationAsync(admin, target);
        var (stop, stopSignIn) = await TestApp.RequestAsync(app, startSignIn.Context);
        await using var __ = stop;

        var back = await stopSignIn.StopImpersonationAsync();
        var (after, afterSignIn) = await TestApp.RequestAsync(app, stopSignIn.Context);
        await using var ___ = after;

        Assert.True(back);
        Assert.Equal(admin.Id.ToString(), afterSignIn.UserManager.GetUserId(afterSignIn.Context.User));
        Assert.Null(afterSignIn.Context.User.ImpersonatorId());
    }

    [Fact]
    public async Task Stopping_after_the_admin_was_blocked_only_signs_out()
    {
        await using var app = await TestApp.CreateAsync();
        var (admin, target) = await AdminAndTargetAsync(app);
        var (start, startSignIn) = await TestApp.RequestAsync(app);
        await using var _ = start;
        await startSignIn.StartImpersonationAsync(admin, target);
        var blocked = (await startSignIn.UserManager.FindByIdAsync(admin.Id.ToString()))!;
        blocked.BlockedAt = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        await startSignIn.UserManager.UpdateAsync(blocked);
        var (stop, stopSignIn) = await TestApp.RequestAsync(app, startSignIn.Context);
        await using var __ = stop;

        var back = await stopSignIn.StopImpersonationAsync();
        var (after, afterSignIn) = await TestApp.RequestAsync(app, stopSignIn.Context);
        await using var ___ = after;

        Assert.False(back);
        Assert.False(afterSignIn.Context.User.Identity?.IsAuthenticated);
    }

    [Fact]
    public async Task Signing_out_everywhere_ends_the_users_other_sessions()
    {
        await using var app = await TestApp.CreateAsync();
        var (request, signIn) = await TestApp.RequestAsync(app);
        await using var _ = request;
        var user = await TestApp.AddUserAsync(request.ServiceProvider);
        var otherDevice = await signIn.CreateUserPrincipalAsync(user);
        signIn.Context.User = await signIn.CreateUserPrincipalAsync(user);

        await signIn.SignOutEverywhereAsync();

        Assert.Null(await signIn.ValidateSecurityStampAsync(otherDevice));
    }

    private static async Task<(TestUser Admin, TestUser Target)> AdminAndTargetAsync(IServiceProvider app)
    {
        await using var scope = app.CreateAsyncScope();
        var admin = await TestApp.AddUserAsync(scope.ServiceProvider);
        await scope.ServiceProvider.GetRequiredService<UserManager<TestUser>>().AddToRoleAsync(admin, LynxfordRoles.Admin);
        return (admin, await TestApp.AddUserAsync(scope.ServiceProvider));
    }
}
