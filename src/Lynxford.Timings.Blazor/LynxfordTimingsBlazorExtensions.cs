using Lynxford.Blazor;
using Lynxford.Operations;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Timings.Blazor;

/// <summary>Registers what the page needs.</summary>
public static class LynxfordTimingsBlazorExtensions
{
    /// <summary>
    /// Call it once at startup after <c>AddLynxfordBlazor</c> and <c>AddOperationTimings</c>, with the app's own texts:
    /// <c>builder.Services.AddLynxfordTimingsBlazor(t => t.Slow = "Повільно");</c>
    /// </summary>
    public static IServiceCollection AddLynxfordTimingsBlazor(this IServiceCollection services, Action<LynxTimingsTexts>? texts = null)
    {
        var configured = new LynxTimingsTexts();
        texts?.Invoke(configured);
        services.AddPermissionCheck<GetTimings, Result<TimingsReport>>(typeof(LynxTimings));
        return services.AddSingleton(s =>
        {
            configured.TimeZone ??= s.GetService<LynxTexts>()?.TimeZone;
            return configured;
        });
    }
}
