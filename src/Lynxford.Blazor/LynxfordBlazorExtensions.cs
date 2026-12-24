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
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(new LynxLoaders());
        // Scoped is one browser tab: its own dialogs and messages.
        services.TryAddScoped<LynxDialogs>();
        services.TryAddScoped<LynxToasts>();
        services.TryAddScoped<PopupLayer>();
        services.TryAddScoped<SafeSender>();
        services.TryAddScoped<PageGuard>();
        services.TryAddScoped(s => new LynxActions(s.GetRequiredService<SafeSender>(), s.GetRequiredService<LynxToasts>(), s.GetRequiredService<LynxTexts>()));
        return services;
    }

    /// <summary>
    /// The app's own loaders instead of the ring, everywhere: animated pictures, one of them at random each time.
    /// <c>builder.Services.AddLynxLoaders("img/wave.svg", "img/flip.svg");</c>
    /// </summary>
    public static IServiceCollection AddLynxLoaders(this IServiceCollection services, params string[] images) =>
        services.Replace(ServiceDescriptor.Singleton(new LynxLoaders(images)));
}
