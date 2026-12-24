using Lynxford.Operations;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lynxford.Notifications.Blazor;

// Without the assembly in AddMediator every click on the bell would fail, and without the behavior the app's checker is never asked.
// Read from the registrations: creating the behavior would create the app's own checker outside of any request.
internal sealed class PermissionCheck(IServiceCollection services) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) =>
        // AddMediator registers the behavior for each operation, an app of its own may do it once for all.
        services.Any(s => (s.ServiceType, s.ImplementationType) ==
                    (typeof(IPipelineBehavior<CountNotices, Result<NoticeCounts>>), typeof(AuthorizationBehavior<CountNotices, Result<NoticeCounts>>))
                || (s.ServiceType, s.ImplementationType) == (typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>)))
            ? Task.CompletedTask
            : throw new InvalidOperationException(
                "The bell has nobody to ask: in AddMediator add typeof(LynxNoticeBell) to Assemblies " +
                "and typeof(AuthorizationBehavior<,>) to PipelineBehaviors.");

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
