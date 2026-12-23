using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Operations;

/// <summary>Runs every <see cref="IServiceInstaller"/> of the app and registers its <see cref="ISettings"/>.</summary>
public static class ServiceInstallerExtensions
{
    /// <summary>
    /// Runs every <see cref="IServiceInstaller"/> in <paramref name="assemblies"/>, internal ones too, in name order so
    /// the registrations are the same on every start: <c>builder.Services.InstallServices(builder.Configuration, typeof(AppDbContext).Assembly)</c>.
    /// Before them, every <see cref="ISettings"/> class is registered by its own interface as a singleton. When the app starts, a
    /// <c>required</c> property that the configuration does not give, a value of the wrong type or a broken <c>[Range]</c> stops it.
    /// </summary>
    public static IServiceCollection InstallServices(
        this IServiceCollection services, IConfiguration configuration, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        var types = assemblies.SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }).ToList();
        SettingsLoader.Add(services, configuration, types.Where(t => typeof(ISettings).IsAssignableFrom(t)));

        var installers = types.Where(t => typeof(IServiceInstaller).IsAssignableFrom(t))
            .OrderBy(t => t.FullName, StringComparer.Ordinal);
        foreach (var installer in installers)
            ((IServiceInstaller)Activator.CreateInstance(installer, nonPublic: true)!).Install(services, configuration);
        return services;
    }
}
