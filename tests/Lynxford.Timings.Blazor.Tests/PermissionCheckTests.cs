using Lynxford.Operations;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lynxford.Timings.Blazor.Tests;

public sealed class PermissionCheckTests : PageTest
{
    [Fact]
    public async Task With_the_check_of_permissions_the_app_starts() =>
        await Services.GetServices<IHostedService>().OfType<PermissionCheck>().Single().StartAsync(CancellationToken.None);

    [Fact]
    public async Task A_check_registered_by_the_app_for_every_operation_counts()
    {
        await using var app = new ServiceCollection().AddScoped(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>))
            .AddLynxfordTimingsBlazor().BuildServiceProvider();

        await app.GetServices<IHostedService>().OfType<PermissionCheck>().Single().StartAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Without_it_the_app_does_not_start()
    {
        await using var app = new ServiceCollection().AddLynxfordTimingsBlazor().BuildServiceProvider();
        var check = app.GetServices<IHostedService>().OfType<PermissionCheck>().Single();

        Assert.Contains("AuthorizationBehavior", (await Assert.ThrowsAsync<InvalidOperationException>(() => check.StartAsync(CancellationToken.None))).Message, StringComparison.Ordinal);
    }
}
