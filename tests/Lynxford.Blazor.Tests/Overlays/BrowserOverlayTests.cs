using System.Diagnostics.CodeAnalysis;
using Microsoft.JSInterop;

namespace Lynxford.Blazor.Tests;

public sealed class BrowserOverlayTests
{
    [Fact]
    public async Task Closing_a_popup_whose_script_is_still_on_its_way_opens_nothing()
    {
        await using var browser = new SlowBrowser();
        await using var overlay = new BrowserOverlay<object>(new());
        var opening = overlay.OpenAsync(browser, "openPopup");
        await overlay.DisposeAsync();

        browser.Script.SetResult(browser);
        await opening;

        Assert.Equal(["import"], browser.Called);
    }

    private sealed class SlowBrowser : IJSRuntime, IJSObjectReference
    {
        public TaskCompletionSource<object> Script { get; } = new();
        public List<string> Called { get; } = [];

        [SuppressMessage("Usage", "VSTHRD003", Justification = "The test ends the task itself.")]
        public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            Called.Add(identifier);
            // What Blazor does with every argument on its way to the browser.
            foreach (var reference in args?.OfType<DotNetObjectReference<object>>() ?? []) _ = reference.Value;
            return (TValue)await Script.Task;
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            InvokeAsync<TValue>(identifier, args);

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
