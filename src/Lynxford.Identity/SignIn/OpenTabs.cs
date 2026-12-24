using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Lynxford.Identity;

// An open Blazor Server tab makes no requests, so the cookie's own check never runs for it. This asks the same question as often:
// a user blocked, deleted or signed out everywhere since becomes nobody in the tab.
internal sealed partial class OpenTabs<TUser>(
    ILoggerFactory loggerFactory, IServiceScopeFactory scopes, IOptions<SecurityStampValidatorOptions> options)
    : RevalidatingServerAuthenticationStateProvider(loggerFactory)
    where TUser : LynxfordUser
{
    private readonly ILogger logger = loggerFactory.CreateLogger<OpenTabs<TUser>>();

    // Zero means "at every request" for the cookie; here it would be a loop without a pause.
    protected override TimeSpan RevalidationInterval =>
        options.Value.ValidationInterval is var interval && interval > TimeSpan.Zero ? interval : TimeSpan.FromMinutes(1);

    protected override async Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState authenticationState, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var signIn = scope.ServiceProvider.GetRequiredService<SignInManager<TUser>>();
            return await signIn.ValidateSecurityStampAsync(authenticationState.User) is not null;
        }
#pragma warning disable CA1031 // the database being away says nothing about the user: signing out every open tab would lose what is typed there
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogNotChecked(logger, ex);
            return true;
        }
    }

    [LoggerMessage(LogLevel.Warning, "An open tab's user could not be checked; asked again at the next check.")]
    private static partial void LogNotChecked(ILogger logger, Exception exception);
}
