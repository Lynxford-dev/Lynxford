using Bunit;
using Lynxford.Blazor;
using Lynxford.Operations;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Email.Blazor.Tests;

// The pages with the app's own mediator, generated in this project: it has to find the handlers inside the package.
public abstract class PageTest : BunitContext, IPermissionChecker
{
    private protected PageTest()
    {
        Services.AddMediator((MediatorOptions o) =>
        {
            o.ServiceLifetime = ServiceLifetime.Scoped;
            o.PipelineBehaviors = [typeof(AuthorizationBehavior<,>)];
        });
        Services.AddOperationScopes();
        Services.AddSingleton<IPermissionChecker>(this);
        Services.AddSingleton<ILetterCatalog>(Catalog);
        Services.AddSingleton<IEmailJournal>(Journal);
        Services.AddLynxfordBlazor();
        Services.AddLynxfordEmailBlazor(t => t.TimeZone = TimeZoneInfo.Utc);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private protected FakeCatalog Catalog { get; } = new();

    private protected FakeJournal Journal { get; } = new();

    private protected HashSet<string> Denied { get; } = [];

    public Task<bool> HasAsync(string permission, CancellationToken ct) => Task.FromResult(!Denied.Contains(permission));
}
