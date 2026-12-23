namespace Lynxford.Blazor;

/// <summary>
/// Short messages in the corner that go away by themselves: <c>Toasts.Success("Saved")</c>. What the user has to act on belongs on
/// the page (<see cref="LynxAlert"/>). Needs a <see cref="LynxHost"/> in the layout.
/// </summary>
public sealed class LynxToasts : IDisposable
{
    private readonly TimeProvider time;
    private readonly CancellationTokenSource ended = new();
    private readonly Lock gate = new();
    private readonly List<Toast> shown = [];

    /// <summary>Created by the container.</summary>
    public LynxToasts(TimeProvider time) => this.time = time;

    internal event Action? Changed;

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
        Changed?.Invoke();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        ended.Cancel();
        ended.Dispose();
    }

    private void Show(string text, LynxTone tone)
    {
        var toast = new Toast(text, tone);
        lock (gate)
        {
            // The same message again (five clicks, five failures) replaces the first one.
            shown.RemoveAll(t => t.Text == text);
            shown.Add(toast);
        }
        Changed?.Invoke();
        _ = CloseLaterAsync(toast);
    }

    private async Task CloseLaterAsync(Toast toast)
    {
        // Bad news takes longer to read.
        var seconds = toast.Tone is LynxTone.Warning or LynxTone.Danger ? 10 : 5;
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(seconds), time, ended.Token);
            Close(toast);
        }
        catch (OperationCanceledException)
        {
            // The tab was closed first.
        }
    }
}
