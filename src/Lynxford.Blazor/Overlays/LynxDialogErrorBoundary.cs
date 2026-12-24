using System.ComponentModel;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Logging;

namespace Lynxford.Blazor;

/// <summary>A dialog that broke is closed and the page under it lives on; without this the whole tab would be lost. For <see cref="LynxHost"/>.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed partial class LynxDialogErrorBoundary : ErrorBoundaryBase
{
    [Inject] private ILogger<LynxDialogs> Logger { get; set; } = default!;
    [Inject] private LynxToasts Toasts { get; set; } = default!;
    [Inject] private LynxTexts Texts { get; set; } = default!;

    /// <summary>The dialog around which it stands.</summary>
    [Parameter, EditorRequired] public LynxDialogHandle Dialog { get; set; } = default!;

    /// <inheritdoc />
    protected override Task OnErrorAsync(Exception exception)
    {
        LogBroken(Logger, exception, Dialog.Component);
        Toasts.Error(Texts.DialogBroke);
        Dialog.End();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (CurrentException is null) builder.AddContent(0, ChildContent);
    }

    [LoggerMessage(LogLevel.Error, "The dialog {Dialog} threw and was closed.")]
    private static partial void LogBroken(ILogger logger, Exception exception, Type dialog);
}
