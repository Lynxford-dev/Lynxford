using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// Something that opens at a button or an input and lies over the page: the base of <see cref="LynxMenu"/>,
/// <see cref="LynxDropdown"/> and <see cref="LynxPick{T}"/>. It is written where it belongs and drawn in <see cref="LynxHost"/>,
/// so no scrolling table or dialog cuts it off. The <see cref="LynxForm"/> and the dialog around it are known inside; other values cascaded
/// by the page do not reach its content.
/// </summary>
public sealed class LynxPopup : ComponentBase, IDisposable
{
    private bool shown;

    [Inject] private PopupLayer Layer { get; set; } = default!;

    [CascadingParameter] internal LynxForm? Form { get; set; }
    [CascadingParameter] internal LynxFormSection? Section { get; set; }
    [CascadingParameter] internal LynxDialogHandle? Dialog { get; set; }

    /// <summary>Whether it is open.</summary>
    [Parameter, EditorRequired] public bool Open { get; set; }

    /// <summary>Escape, a click elsewhere, or the end of its work: set <see cref="Open"/> to false.</summary>
    [Parameter, EditorRequired] public EventCallback OnClose { get; set; }

    /// <summary>The HTML id of the element it opens at.</summary>
    [Parameter, EditorRequired] public string Anchor { get; set; } = "";

    /// <summary>What it holds, and so where the focus goes and what the keys do.</summary>
    [Parameter] public LynxPopupKind Kind { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>The content.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    internal LynxPopupSlot? Slot { get; set; }

    // As if it had broken here, in the page: its error boundary takes it, and without one the tab ends, as after any other button.
    internal async Task BreakAsync(Exception exception)
    {
        // Not in the middle of the drawing that broke: the page's boundary would then draw nothing.
        await Task.Yield();
        await OnClose.InvokeAsync();
        await DispatchExceptionAsync(exception);
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (Open == shown)
        {
            Slot?.Refresh();
            return;
        }
        shown = Open;
        if (Open) Layer.Show(this);
        else Layer.Hide(this);
    }

    /// <inheritdoc />
    public void Dispose() => Layer.Hide(this);
}
