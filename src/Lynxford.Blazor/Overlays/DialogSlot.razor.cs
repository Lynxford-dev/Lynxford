using System.ComponentModel;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lynxford.Blazor;

/// <summary>One open dialog on the page: the shade around it, and the keyboard kept inside. For <see cref="LynxHost"/>.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed partial class DialogSlot : ComponentBase, IAsyncDisposable
{
    private readonly BrowserOverlay<DialogSlot> browser;
    private ElementReference layer;

    /// <summary>Created by <see cref="LynxHost"/>.</summary>
    public DialogSlot() => browser = new(this);

    [Inject] private IJSRuntime JS { get; set; } = default!;

    /// <summary>What is shown.</summary>
    [Parameter, EditorRequired] public LynxDialogHandle Dialog { get; set; } = default!;

    /// <summary>Escape, or a click beside the dialog.</summary>
    [JSInvokable("Close")] public void Close() => Dialog.Cancel();

    /// <inheritdoc />
    protected override Task OnAfterRenderAsync(bool firstRender) =>
        firstRender ? browser.OpenAsync(JS, "openDialog", layer) : Task.CompletedTask;

    /// <inheritdoc />
    public ValueTask DisposeAsync() => browser.DisposeAsync();
}
