using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lynxford.Operations.Tests;

// What the packages with operations of their own call.
public sealed class PermissionCheckTests
{
    [Fact]
    public async Task Each_package_is_checked_and_not_only_the_first()
    {
        var services = new ServiceCollection()
            .AddScoped<IPipelineBehavior<First, Result<int>>, AuthorizationBehavior<First, Result<int>>>();
        services.AddPermissionCheck<First, Result<int>>(typeof(First));
        services.AddPermissionCheck<Second, Result<int>>(typeof(Second));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => StartAsync(services));

        Assert.Contains("typeof(Second)", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_step_the_app_registered_for_every_operation_counts()
    {
        var services = new ServiceCollection().AddScoped(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        services.AddPermissionCheck<First, Result<int>>(typeof(First));

        await StartAsync(services);
    }

    private static async Task StartAsync(IServiceCollection services)
    {
        await using var app = services.BuildServiceProvider();
        foreach (var check in app.GetServices<IHostedService>().OfType<IHostedLifecycleService>())
            await check.StartingAsync(CancellationToken.None);
    }

    internal sealed record First : IReadOperation<Result<int>>
    {
        public static string Permission => "first";
    }

    internal sealed record Second : IReadOperation<Result<int>>
    {
        public static string Permission => "second";
    }
}
