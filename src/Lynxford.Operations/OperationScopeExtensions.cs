using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lynxford.Operations;

/// <summary>Registers <see cref="ScopedSender"/>.</summary>
public static class OperationScopeExtensions
{
    /// <summary>
    /// Makes <see cref="ISender"/> run every message in its own <see cref="OperationScope"/>. Call it after
    /// <c>AddMediator</c>, whose <see cref="ISender"/> it replaces; <see cref="IMediator"/> stays the plain one inside.
    /// The app does not start when its operations have permissions and no <see cref="AuthorizationBehavior{TMessage, TResponse}"/>
    /// in the pipeline asks for them. A scoped service that needs the circuit's user takes it from <see cref="OperationScope.FromCaller{T}"/>.
    /// </summary>
    public static IServiceCollection AddOperationScopes(this IServiceCollection services)
    {
        services.AddScoped<OperationScope>();
        // First of every pipeline: nothing runs before the scope is known to be the operation's own.
        services.Insert(0, ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(OperationScopeGuard<,>)));
        services.Replace(ServiceDescriptor.Scoped<ISender, ScopedSender>());
        services.AddStartupCheck(_ => RefuseWithoutAuthorization(services));
        return services;
    }

    // Read from the registrations: creating the step would create the app's own checker outside of any request.
    private static void RefuseWithoutAuthorization(IServiceCollection services)
    {
        var types = services.Where(s => !s.IsKeyedService).Select(s => s.ImplementationType).OfType<Type>().ToList();
        if (types.Any(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(AuthorizationBehavior<,>))) return;
        var open = types.SelectMany(t => t.GetInterfaces())
            .Where(i => i.IsGenericType && (i.GetGenericTypeDefinition() == typeof(ICommandHandler<,>) || i.GetGenericTypeDefinition() == typeof(IQueryHandler<,>)))
            .Select(i => i.GetGenericArguments()[0]).Where(m => typeof(IAuthorizedMessage).IsAssignableFrom(m)).Select(m => m.Name).Distinct().Order().Take(3).ToList();
        if (open.Count > 0)
            throw new InvalidOperationException(
                $"Nobody asks for the permissions of the operations ({string.Join(", ", open)}…), so everyone may do everything: put " +
                "typeof(AuthorizationBehavior<,>) first in PipelineBehaviors in AddMediator.");
    }
}
