using System.Globalization;
using Bunit;
using Lynxford.Blazor;
using Lynxford.Operations;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Timings.Blazor.Tests;

// The page with the app's own mediator, generated in this project: it has to find the handler inside the package. The numbers come from
// Answer instead of a database, after the check of the permission.
public abstract class PageTest : BunitContext, IPermissionChecker
{
    private protected static readonly DateTime Now = new(2026, 12, 25, 13, 30, 0, DateTimeKind.Utc);

    private protected PageTest()
    {
        Services.AddMediator((MediatorOptions o) =>
        {
            o.ServiceLifetime = ServiceLifetime.Scoped;
            o.PipelineBehaviors = [typeof(AuthorizationBehavior<,>), typeof(Answer)];
        });
        Services.AddOperationScopes();
        Services.AddSingleton<IPermissionChecker>(this);
        Services.AddSingleton<PageTest>(this);
        Services.AddSingleton<TimeProvider>(new Clock());
        Services.AddScoped(_ => new OperationTimings(_ => throw new NotSupportedException("The page is tested without a database")));
        Services.AddLynxfordBlazor(t => t.Culture = CultureInfo.GetCultureInfo("uk-UA"));
        Services.AddLynxfordTimingsBlazor(t => t.TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Helsinki"));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private protected List<int> Asked { get; } = [];

    private protected TimingsReport Report { get; set; } = new([], [], []);

    private protected HashSet<string> Denied { get; } = [];

    public Task<bool> HasAsync(string permission, CancellationToken ct) => Task.FromResult(!Denied.Contains(permission));

    internal sealed class Answer(PageTest test) : IPipelineBehavior<GetTimings, Result<TimingsReport>>
    {
        public ValueTask<Result<TimingsReport>> Handle(
            GetTimings message, MessageHandlerDelegate<GetTimings, Result<TimingsReport>> next, CancellationToken cancellationToken)
        {
            test.Asked.Add(message.Days);
            return ValueTask.FromResult(Result.Ok(test.Report));
        }
    }

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
