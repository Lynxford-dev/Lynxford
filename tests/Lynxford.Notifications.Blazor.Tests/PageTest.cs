using Bunit;
using Lynxford.Blazor;
using Lynxford.Data;
using Lynxford.Operations;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Notifications.Blazor.Tests;

// The components with the app's own mediator, generated in this project: it has to find the handlers inside the package.
public abstract class PageTest : BunitContext, IPermissionChecker, ICurrentUserId<Guid>
{
    private protected static readonly Guid Ann = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private protected PageTest()
    {
        Services.AddMediator((MediatorOptions o) =>
        {
            o.ServiceLifetime = ServiceLifetime.Scoped;
            o.PipelineBehaviors = [typeof(AuthorizationBehavior<,>)];
        });
        Services.AddOperationScopes();
        Services.AddSingleton<IPermissionChecker>(this);
        Services.AddSingleton<ICurrentUserId<Guid>>(this);
        Services.AddSingleton<LiveSignals>();
        Services.AddSingleton<FakeFeed>();
        Services.AddSingleton<INoticeFeed>(s => s.GetRequiredService<FakeFeed>());
        Services.AddSingleton<INoticeChoices>(Choices);
        Services.AddLynxfordBlazor(t => t.TimeZone = TimeZoneInfo.Utc);
        Services.AddLynxfordNotificationsBlazor();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private protected FakeFeed Feed => Services.GetRequiredService<FakeFeed>();

    private protected FakeChoices Choices { get; } = new();

    private protected LiveSignals Signals => Services.GetRequiredService<LiveSignals>();

    public Task<bool> HasAsync(string permission, CancellationToken ct) => Task.FromResult(permission == NoticePermissions.Own);

    public ValueTask<Guid?> GetAsync(CancellationToken ct) => ValueTask.FromResult<Guid?>(Ann);
}
