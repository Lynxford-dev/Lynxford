using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lynxford.Operations;

internal static class StartupCheckExtensions
{
    // AddSingleton, not AddHostedService: that one keeps a single registration per type.
    public static void AddStartupCheck(this IServiceCollection services, Action<IServiceProvider> check) =>
        services.AddSingleton<IHostedService>(provider => new StartupCheck(() => check(provider)));

    // For a package with operations of its own: AddOperationScopes sees only those AddMediator knows, and an app easily forgets to name the
    // package there. TMessage is any one of its operations, component the type the app names.
    public static void AddPermissionCheck<TMessage, TResponse>(this IServiceCollection services, Type component)
        where TMessage : IMessage, IAuthorizedMessage
        where TResponse : Result, IOperationResult<TResponse> =>
        services.AddStartupCheck(_ =>
        {
            // AddMediator registers the step for each operation, an app of its own may do it once for all.
            if (!services.Any(s => (s.ServiceType, s.ImplementationType) ==
                        (typeof(IPipelineBehavior<TMessage, TResponse>), typeof(AuthorizationBehavior<TMessage, TResponse>))
                    || (s.ServiceType, s.ImplementationType) == (typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>))))
                throw new InvalidOperationException(
                    $"Nobody asks who may use {component.Name}: in AddMediator add typeof({component.Name}) to Assemblies " +
                    "and typeof(AuthorizationBehavior<,>) to PipelineBehaviors.");
        });
}
