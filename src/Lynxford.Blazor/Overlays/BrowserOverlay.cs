using Microsoft.JSInterop;

namespace Lynxford.Blazor;

/// <summary>The browser's half of an open dialog or popup: where it stands, the focus, the keys. Ends with the component.</summary>
/// <typeparam name="TOwner">The component whose <c>Close</c> the browser calls.</typeparam>
internal sealed class BrowserOverlay<TOwner>(TOwner owner) : IAsyncDisposable where TOwner : class
{
    private readonly DotNetObjectReference<TOwner> reference = DotNetObjectReference.Create(owner);
    private IJSObjectReference? opened;
    private bool closed;

    public async Task OpenAsync(IJSRuntime js, string function, params object?[] args)
    {
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./_content/Lynxford.Blazor/lynx-overlays.js");
        // Closed while the script was still on its way: there is nothing left to open.
        if (closed) return;
        opened = await module.InvokeAsync<IJSObjectReference>(function, [reference, .. args]);
        // Closed while the browser was still opening it.
        if (closed) await DisposeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        closed = true;
        reference.Dispose();
        if (opened is null) return;
        try
        {
            await opened.InvokeVoidAsync("close");
            await opened.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The tab is gone, and the overlay with it.
        }
    }
}
