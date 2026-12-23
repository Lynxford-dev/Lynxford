using Lynxford.Operations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lynxford.Blazor;

/// <summary>Registers what the components need.</summary>
public static class LynxfordBlazorExtensions
{
    /// <summary>
    /// Call it once at startup, with the app's own texts:
    /// <c>builder.Services.AddLynxfordBlazor(t => t.CheckFields = "Перевірте:");</c>
    /// </summary>
    public static IServiceCollection AddLynxfordBlazor(this IServiceCollection services, Action<LynxTexts>? texts = null)
    {
        var configured = new LynxTexts();
        texts?.Invoke(configured);
        services.AddSingleton(configured);
        services.TryAddScoped<OperationChecker>();
        return services;
    }
}
