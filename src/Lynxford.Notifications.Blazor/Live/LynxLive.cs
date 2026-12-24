using Lynxford.Blazor;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Notifications.Blazor;

/// <summary>
/// Keeps a part of the page up to date. It draws nothing: <c>&lt;LynxLive Topic="new ChatsOf(companyId)" OnChange="ReloadAsync" /&gt;</c>
/// calls <see cref="OnChange"/> after every <c>signals.Publish(new ChatsOf(companyId))</c>, whoever made it.
/// </summary>
public sealed class LynxLive : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource ended = new();
    private object? listeningTo;
    private IDisposable? subscription;
    private int waiting;

    [Inject] private LiveSignals Signals { get; set; } = default!;
    [Inject] private TimeProvider Time { get; set; } = default!;
    [Inject] private PageGuard Guard { get; set; } = default!;

    /// <summary>What to listen to: a record with the ids in it. Null listens to nothing.</summary>
    [Parameter, EditorRequired] public object? Topic { get; set; }

    /// <summary>Something has changed: load it again.</summary>
    [Parameter, EditorRequired] public EventCallback OnChange { get; set; }

    /// <summary>How long to gather signals before the one call: fifty messages at once are read once.</summary>
    [Parameter] public TimeSpan Delay { get; set; } = TimeSpan.FromMilliseconds(300);

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (Equals(Topic, listeningTo)) return;
        subscription?.Dispose();
        listeningTo = Topic;
        subscription = Topic is null ? null : Signals.Subscribe(Topic, Changed);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        subscription?.Dispose();
        ended.Cancel();
        ended.Dispose();
    }

    private void Changed()
    {
        if (Interlocked.Exchange(ref waiting, 1) == 0) _ = TellAsync();
    }

    private async Task TellAsync()
    {
        try
        {
            await Task.Delay(Delay, Time, ended.Token);
            // Before the page reads: a change made while it reads needs another call.
            Volatile.Write(ref waiting, 0);
            await InvokeAsync(() => ended.IsCancellationRequested
                ? Task.CompletedTask : Guard.RunAsync(() => OnChange.InvokeAsync(), nameof(OnChange)));
        }
        catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException)
        {
            // The page was closed meanwhile.
        }
    }
}
