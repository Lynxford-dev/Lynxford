using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Operations;

/// <summary>Turns the cache of <see cref="ICached"/> reads on.</summary>
public static class OperationCacheExtensions
{
    /// <summary>
    /// Adds <see cref="OperationCache"/> and its step. Call it after <c>AddMediator</c> and after every other step of the
    /// pipeline: a check placed behind the cache would be skipped, so then the app does not start.
    /// </summary>
    public static IServiceCollection AddOperationCache(this IServiceCollection services)
    {
        services.AddSingleton<OperationCache>();
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(CacheBehavior<,>));
        services.AddStartupCheck(_ => RefuseStepsAfterCache(services));
        return services;
    }

    private static void RefuseStepsAfterCache(IServiceCollection services)
    {
        var last = services.Last(s => s.ServiceType.IsGenericType && s.ServiceType.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>));
        if (last.ImplementationType != typeof(CacheBehavior<,>))
            throw new InvalidOperationException(
                $"{last.ImplementationType?.Name ?? "A pipeline step"} is registered after AddOperationCache, so a remembered answer would skip it: " +
                "call AddOperationCache last.");
    }
}
