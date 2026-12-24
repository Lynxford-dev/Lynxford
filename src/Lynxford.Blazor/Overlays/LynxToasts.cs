namespace Lynxford.Blazor;

/// <summary>
/// Short messages in the corner that go away by themselves: <c>Toasts.Success("Saved")</c>. What the user has to act on belongs on
/// the page (<see cref="LynxAlert"/>). A few are shown at a time (<see cref="LynxHost.MaxToasts"/>), the rest wait their turn. Needs a <see cref="LynxHost"/> in the layout.
/// </summary>
public sealed class LynxToasts : IDisposable
{
    private readonly TimeProvider time;
    private readonly CancellationTokenSource ended = new();
    private readonly Lock gate = new();
    private readonly List<Toast> shown = [];
    private readonly Queue<Toast> waiting = [];

    /// <summary>Created by the container.</summary>
    public LynxToasts(TimeProvider time) => this.time = time;

    internal event Action? Changed;

    internal int Max { get; set; } = 5;

    internal IReadOnlyList<Toast> Shown
    {
        get
        {
            lock (gate) return [.. shown];
        }
    }

    /// <summary>It worked.</summary>
    public void Success(string text) => Show(text, LynxTone.Success);

    /// <summary>Good to know.</summary>
    public void Info(string text) => Show(text, LynxTone.Info);

    /// <summary>It worked, but something needs attention.</summary>
    public void Warning(string text) => Show(text, LynxTone.Warning);

    /// <summary>It did not work.</summary>
    public void Error(string text) => Show(text, LynxTone.Danger);

    internal void Close(Toast toast)
    {
        lock (gate) shown.Remove(toast);
        ShowNext();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        ended.Cancel();
        ended.Dispose();
    }

    private void Show(string text, LynxTone tone)
    {
        lock (gate) waiting.Enqueue(new(text, tone));
        ShowNext();
    }

    private void ShowNext()
    {
        lock (gate)
        {
            while (shown.Count < Max && waiting.TryDequeue(out var next))
            {
                shown.Add(next);
                // Its time starts now, not when it joined the queue.
                _ = CloseLaterAsync(next);
            }
        }
        Changed?.Invoke();
    }

    private async Task CloseLaterAsync(Toast toast)
    {
        // Bad news takes longer to read.
        var seconds = toast.Tone is LynxTone.Warning or LynxTone.Danger ? 10 : 5;
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(seconds), time, ended.Token);
            while (toast.Held) await Task.Delay(TimeSpan.FromSeconds(1), time, ended.Token);
            Close(toast);
        }
        catch (OperationCanceledException)
        {
            // The tab was closed first.
        }
    }
}
