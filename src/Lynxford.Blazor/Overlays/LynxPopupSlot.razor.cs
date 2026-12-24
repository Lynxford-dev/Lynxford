using System.ComponentModel;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Lynxford.Blazor;

/// <summary>One open popup. For <see cref="LynxHost"/>.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed partial class LynxPopupSlot : ComponentBase, IAsyncDisposable
{
    private readonly BrowserOverlay<LynxPopupSlot> browser;
    private ElementReference element;

    /// <summary>Created by <see cref="LynxHost"/>.</summary>
    public LynxPopupSlot() => browser = new(this);

    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private PageGuard Guard { get; set; } = default!;

    /// <summary>What is shown.</summary>
    [Parameter, EditorRequired] public LynxPopup Popup { get; set; } = default!;

    /// <summary>Escape, or a click elsewhere.</summary>
    [JSInvokable("Close")] public Task CloseAsync() => Popup.OnClose.InvokeAsync();

    internal void Refresh() => StateHasChanged();

    /// <inheritdoc />
    protected override void OnInitialized() => Popup.Slot = this;

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Without its script it could be neither placed nor closed.
        if (firstRender && !await Guard.RunAsync(() => browser.OpenAsync(JS, "openPopup", element, Popup.Anchor, Popup.Kind.ToString()), "openPopup"))
            await CloseAsync();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        Popup.Slot = null;
        return browser.DisposeAsync();
    }
}
