using System.ComponentModel;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Lynxford.Blazor;

/// <summary>
/// A popup is drawn in <see cref="LynxHost"/>, far from the page that wrote it: what breaks in it is handed back to that page,
/// where an <c>ErrorBoundary</c> may stand. For <see cref="LynxHost"/>.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class LynxPopupErrorBoundary : ErrorBoundaryBase
{
    /// <summary>The popup inside.</summary>
    [Parameter, EditorRequired] public LynxPopup Popup { get; set; } = default!;

    /// <inheritdoc />
    protected override Task OnErrorAsync(Exception exception) => Popup.BreakAsync(exception);

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (CurrentException is null) builder.AddContent(0, ChildContent);
    }
}
