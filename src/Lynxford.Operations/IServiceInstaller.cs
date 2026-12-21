using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Operations;

/// <summary>
/// Registers one feature's services, next to the feature: <c>internal sealed class ClientsInstaller : IServiceInstaller</c>.
/// <see cref="ServiceInstallerExtensions.InstallServices"/> finds and runs every one, so no central list grows.
/// </summary>
public interface IServiceInstaller
{
    /// <summary>Adds the feature's services, with the lifetimes it needs.</summary>
    void Install(IServiceCollection services, IConfiguration configuration);
}
