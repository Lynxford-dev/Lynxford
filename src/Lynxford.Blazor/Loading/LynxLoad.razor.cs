using Mediator;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// Loads one part of the page and shows it: <c>&lt;LynxLoad Operation="new GetOrder(id)" Context="order"&gt;…</c>. A loader stands
/// in its place, the rest of the page works meanwhile; a failure is shown there too, with a button to try again.
/// </summary>
/// <typeparam name="T">What the operation answers with; taken from <see cref="Operation"/>.</typeparam>
public sealed partial class LynxLoad<T> : ComponentBase, IDisposable
{
    private IQuery<Result<T>>? sent;
    private Result<T>? loaded;
    private Failure? failure;
    private bool loading;
    private CancellationTokenSource? running;

    [Inject] private SafeSender Sender { get; set; } = default!;

    /// <summary>
    /// What to load. It is loaded again when the operation is no longer equal to the last one, so make it a record of plain
    /// values: a list inside is compared by reference.
    /// </summary>
    [Parameter, EditorRequired] public IQuery<Result<T>> Operation { get; set; } = default!;

    /// <summary>It has come: fill in the form's command from it.</summary>
    [Parameter] public EventCallback<T> OnLoaded { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>
    /// What stands there the first time instead of a <see cref="LynxLoader"/>: one with a text of its own, or an empty shape of what
    /// will come.
    /// </summary>
    [Parameter] public RenderFragment? Waiting { get; set; }

    /// <summary>What to show when it has come.</summary>
    [Parameter] public RenderFragment<T>? ChildContent { get; set; }

    /// <summary>Loads the same once more, after a change. What is on the screen stays there until the new comes.</summary>
    public async Task ReloadAsync()
    {
        if (running is not null) await running.CancelAsync();
        running?.Dispose();
        var mine = running = new CancellationTokenSource();
        sent = Operation;
        failure = null;
        loading = true;
        StateHasChanged();
        try
        {
            var result = await Sender.SendAsync(sent, mine.Token);
            // An answer to the previous question may come after the next one was asked.
            if (mine != running) return;
            loading = false;
            // Without the type: what SafeSender makes of an exception is a plain failure.
            failure = result.Failure;
            loaded = result.IsSuccess ? (Result<T>)result : null;
            if (loaded is { IsSuccess: true }) await OnLoaded.InvokeAsync(loaded.Value);
            StateHasChanged();
        }
        catch (OperationCanceledException) when (mine.IsCancellationRequested)
        {
            // The page asks for something else now, or has gone.
        }
    }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync() => Operation.Equals(sent) ? Task.CompletedTask : ReloadAsync();

    /// <inheritdoc />
    public void Dispose()
    {
        running?.Cancel();
        running?.Dispose();
        running = null;
    }
}
