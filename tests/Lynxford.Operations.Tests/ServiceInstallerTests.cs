using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Operations.Tests;

public class ServiceInstallerTests
{
    [Fact]
    public void Every_installer_in_the_assembly_runs_internal_ones_too()
    {
        var services = new ServiceCollection();

        services.InstallServices(new ConfigurationBuilder().Build(), typeof(ServiceInstallerTests).Assembly);

        using var provider = services.BuildServiceProvider();
        Assert.Equal("notes", provider.GetRequiredService<NotesClock>().Feature);
    }

    internal sealed record NotesClock(string Feature);

    private sealed class NotesInstaller : IServiceInstaller
    {
        public void Install(IServiceCollection services, IConfiguration configuration) =>
            services.AddSingleton(new NotesClock("notes"));
    }
}
