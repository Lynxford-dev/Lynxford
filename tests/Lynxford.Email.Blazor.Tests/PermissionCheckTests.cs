using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lynxford.Email.Blazor.Tests;

public sealed class PermissionCheckTests : PageTest
{
    [Fact]
    public async Task With_the_package_named_in_the_mediator_the_app_starts()
    {
        foreach (var check in Services.GetServices<IHostedService>().OfType<IHostedLifecycleService>())
            await check.StartingAsync(CancellationToken.None);
    }

    [Fact]
    public async Task Without_it_the_app_does_not_start_and_says_what_to_add()
    {
        await using var app = new ServiceCollection().AddLynxfordEmailBlazor().BuildServiceProvider();
        var check = (IHostedLifecycleService)app.GetServices<IHostedService>().Single();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => check.StartingAsync(CancellationToken.None));

        Assert.Contains("add typeof(LynxEmailJournal) to Assemblies", error.Message, StringComparison.Ordinal);
    }
}
