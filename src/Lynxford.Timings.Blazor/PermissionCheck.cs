using Lynxford.Operations;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lynxford.Timings.Blazor;

// Without the behavior nobody asks for the page's permission, and nothing says so: the timings are open to everyone.
// Read from the registrations: creating the behavior would create the app's own checker outside of any request.
internal sealed class PermissionCheck(IServiceCollection services) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) =>
        // AddMediator registers the behavior for each operation, an app of its own may do it once for all.
        services.Any(s => (s.ServiceType, s.ImplementationType) ==
                    (typeof(IPipelineBehavior<GetTimings, Result<TimingsReport>>), typeof(AuthorizationBehavior<GetTimings, Result<TimingsReport>>))
                || (s.ServiceType, s.ImplementationType) == (typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>)))
            ? Task.CompletedTask
            : throw new InvalidOperationException(
                "Nobody checks who may see the timings: in AddMediator add typeof(LynxTimings) to Assemblies " +
                "and typeof(AuthorizationBehavior<,>) to PipelineBehaviors.");

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
