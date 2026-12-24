using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Logging;

namespace Lynxford.Blazor;

/// <summary>
/// The last net under a page: <c>&lt;LynxErrorBoundary&gt;@Body&lt;/LynxErrorBoundary&gt;</c> in the layout, in its interactive part.
/// A page that breaks while it is drawn is logged and gives way to a message with a button to try again; the menu around it
/// works, and the next page is shown as usual.
/// </summary>
public sealed partial class LynxErrorBoundary : ErrorBoundaryBase
{
    [Inject] private ILogger<LynxErrorBoundary> Logger { get; set; } = default!;
    [Inject] private LynxTexts Texts { get; set; } = default!;

    /// <inheritdoc />
    protected override Task OnErrorAsync(Exception exception)
    {
        LogBroken(Logger, exception);
        return Task.CompletedTask;
    }

    // The layout is drawn again: most often because the user has gone to another page.
    /// <inheritdoc />
    protected override void OnParametersSet() => Recover();

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (CurrentException is null)
        {
            builder.AddContent(0, ChildContent);
            return;
        }
        builder.OpenComponent<LynxLoadFailure>(1);
        builder.AddComponentParameter(2, nameof(LynxLoadFailure.Text), Texts.Failed);
        builder.AddComponentParameter(3, nameof(LynxLoadFailure.OnRetry), EventCallback.Factory.Create(this, Recover));
        builder.CloseComponent();
    }

    [LoggerMessage(LogLevel.Error, "A page threw and was replaced with a message.")]
    private static partial void LogBroken(ILogger logger, Exception exception);
}
