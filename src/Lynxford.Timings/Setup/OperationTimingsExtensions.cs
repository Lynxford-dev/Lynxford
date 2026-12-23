using Lynxford.Operations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lynxford.Timings;

/// <summary>Turns the timings on.</summary>
public static class OperationTimingsExtensions
{
    /// <summary>
    /// Keeps the time of every operation that passes <see cref="TelemetryBehavior{TMessage, TResponse}"/> in the app's
    /// database, and registers <see cref="OperationTimings"/> to read it. The app also needs <c>ApplyLynxfordTimings</c>
    /// in the model; without it the app stops at startup.
    /// </summary>
    /// <typeparam name="TContext">The context that holds the timings, registered with <c>AddDbContextFactory</c>.</typeparam>
    /// <typeparam name="TUserId">The user id's type, as in <c>UseLynxford</c>.</typeparam>
    /// <param name="services">The services.</param>
    /// <param name="configure">How long to keep them.</param>
    public static IServiceCollection AddOperationTimings<TContext, TUserId>(
        this IServiceCollection services, Action<OperationTimingsOptions>? configure = null)
        where TContext : DbContext
        where TUserId : struct
    {
        var options = new OperationTimingsOptions();
        configure?.Invoke(options);

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(options);
        services.AddSingleton<TimingsBuffer>();
        services.AddScoped<IOperationRecorder, TimingsRecorder<TUserId>>();
        services.AddScoped(sp =>
        {
            var factory = sp.GetRequiredService<IDbContextFactory<TContext>>();
            return new OperationTimings(async ct => await factory.CreateDbContextAsync(ct));
        });
        services.AddHostedService<TimingsWriter>();
        return services;
    }
}
