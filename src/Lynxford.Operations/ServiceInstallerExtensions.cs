using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Operations;

/// <summary>Runs every <see cref="IServiceInstaller"/> of the app.</summary>
public static class ServiceInstallerExtensions
{
    /// <summary>
    /// Runs every <see cref="IServiceInstaller"/> in <paramref name="assemblies"/>, internal ones too, in name order so
    /// the registrations are the same on every start: <c>builder.Services.InstallServices(builder.Configuration, typeof(AppDbContext).Assembly)</c>.
    /// </summary>
    public static IServiceCollection InstallServices(
        this IServiceCollection services, IConfiguration configuration, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        var installers = assemblies.SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IServiceInstaller).IsAssignableFrom(t))
            .OrderBy(t => t.FullName, StringComparer.Ordinal);
        foreach (var installer in installers)
            ((IServiceInstaller)Activator.CreateInstance(installer, nonPublic: true)!).Install(services, configuration);
        return services;
    }
}
