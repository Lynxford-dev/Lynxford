using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lynxford.Operations;

internal static class StartupCheckExtensions
{
    // AddSingleton, not AddHostedService: that one keeps a single registration per type.
    public static void AddStartupCheck(this IServiceCollection services, Action<IServiceProvider> check) =>
        services.AddSingleton<IHostedService>(provider => new StartupCheck(() => check(provider)));
}
