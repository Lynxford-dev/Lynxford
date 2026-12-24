using System.ComponentModel;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lynxford.Blazor;

/// <summary>One open dialog on the page: the shade around it, and the keyboard kept inside. For <see cref="LynxHost"/>.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed partial class LynxDialogSlot : ComponentBase, IAsyncDisposable
{
    private readonly BrowserOverlay<LynxDialogSlot> browser;
    private ElementReference layer;

    /// <summary>Created by <see cref="LynxHost"/>.</summary>
    public LynxDialogSlot() => browser = new(this);

    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private PageGuard Guard { get; set; } = default!;

    /// <summary>What is shown.</summary>
    [Parameter, EditorRequired] public LynxDialogHandle Dialog { get; set; } = default!;

    /// <summary>Escape, or a click beside the dialog.</summary>
    [JSInvokable("Close")] public void Close() => Dialog.Cancel();

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Without its script the keyboard would stay on the page under it.
        if (firstRender && !await Guard.RunAsync(() => browser.OpenAsync(JS, "openDialog", layer), "openDialog")) Dialog.End();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => browser.DisposeAsync();
}
