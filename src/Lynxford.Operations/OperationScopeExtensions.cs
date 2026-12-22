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
    /// A scoped service that needs the circuit's user takes it from <see cref="OperationScope.FromCaller{T}"/>.
    /// </summary>
    public static IServiceCollection AddOperationScopes(this IServiceCollection services)
    {
        services.AddScoped<OperationScope>();
        // First of every pipeline: nothing runs before the scope is known to be the operation's own.
        services.Insert(0, ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(OperationScopeGuard<,>)));
        services.Replace(ServiceDescriptor.Scoped<ISender, ScopedSender>());
        return services;
    }
}
