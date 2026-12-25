using Lynxford.Operations;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Notifications.Blazor;

/// <summary>Registers what the components need.</summary>
public static class LynxfordNotificationsBlazorExtensions
{
    /// <summary>
    /// Call it once at startup after <c>AddLynxfordBlazor</c> and <c>AddLynxfordNotifications</c>, with the app's own texts:
    /// <c>builder.Services.AddLynxfordNotificationsBlazor(t => t.Confirm = "Ознайомлений");</c>
    /// </summary>
    public static IServiceCollection AddLynxfordNotificationsBlazor(this IServiceCollection services, Action<LynxNoticeTexts>? texts = null)
    {
        var configured = new LynxNoticeTexts();
        texts?.Invoke(configured);
        services.AddPermissionCheck<CountNotices, Result<NoticeCounts>>(typeof(LynxNoticeBell));
        return services.AddSingleton(configured);
    }
}
