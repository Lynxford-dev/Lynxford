using Lynxford.Blazor;
using Lynxford.Operations;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Email.Blazor;

/// <summary>Registers what the pages need.</summary>
public static class LynxfordEmailBlazorExtensions
{
    /// <summary>
    /// Call it once at startup after <c>AddLynxfordBlazor</c> and <c>AddLynxfordEmail</c>, with the app's own texts:
    /// <c>builder.Services.AddLynxfordEmailBlazor(t => t.SendAgain = "Надіслати ще раз");</c>
    /// </summary>
    public static IServiceCollection AddLynxfordEmailBlazor(this IServiceCollection services, Action<LynxEmailTexts>? texts = null)
    {
        var configured = new LynxEmailTexts();
        texts?.Invoke(configured);
        services.AddPermissionCheck<GetEmail, Result<EmailDetails>>(typeof(LynxEmailJournal));
        return services.AddSingleton(s =>
        {
            configured.TimeZone ??= s.GetService<LynxTexts>()?.TimeZone;
            return configured;
        });
    }
}
