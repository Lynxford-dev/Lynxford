using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// Columns of cards, moved between them with the mouse. A finger or the keyboard cannot drag, so what a move does must also be
/// possible in the card itself: a <see cref="LynxMenu"/>, or the dialog it opens.
/// </summary>
/// <typeparam name="T">One card.</typeparam>
/// <typeparam name="TColumn">What tells the columns apart: a status.</typeparam>
public sealed partial class LynxBoard<T, TColumn> : ComponentBase where T : class
{
    // Where a card was dropped: it stands there until the page has saved the move and given new items.
    private readonly Dictionary<T, TColumn> moving = [];
    private T? held;

    [Inject] private PageGuard Guard { get; set; } = default!;

    /// <summary>The cards of all the columns.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<T> Items { get; set; } = [];

    /// <summary>The columns, from left to right.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<LynxOption<TColumn>> Columns { get; set; } = [];

    /// <summary>The column a card belongs to: <c>o => o.Status</c>.</summary>
    [Parameter, EditorRequired] public Func<T, TColumn> Column { get; set; } = default!;

    /// <summary>Whether the user may move this card to this column. Any card to any column when not given.</summary>
    [Parameter] public Func<T, TColumn, bool>? CanDrop { get; set; }

    /// <summary>A card was dropped on another column: save it and load the items again. Until this ends the card stands there.</summary>
    [Parameter, EditorRequired] public EventCallback<(T Item, TColumn To)> OnMoved { get; set; }

    /// <summary>The card.</summary>
    [Parameter] public RenderFragment<T>? ChildContent { get; set; }

    /// <summary>The top of a column, instead of its text and the number of cards.</summary>
    [Parameter] public RenderFragment<LynxOption<TColumn>>? Header { get; set; }

    /// <summary>As high as its parent, which needs a height or is a flex column.</summary>
    [Parameter] public bool Fill { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    private TColumn ColumnOf(T item) => moving.TryGetValue(item, out var to) ? to : Column(item);

    private bool CanMove(T item) => !moving.ContainsKey(item) && Columns.Any(c => Allowed(item, c.Value));

    private bool Takes(TColumn column) => held is not null && Allowed(held, column);

    private bool Allowed(T item, TColumn to) => !Same(Column(item), to) && CanDrop?.Invoke(item, to) != false;

    private void Take(T item) => held = CanMove(item) ? item : null;

    private async Task DropAsync(TColumn to)
    {
        if (held is not { } item || !Takes(to)) return;
        held = null;
        moving[item] = to;
        try
        {
            await Guard.RunAsync(() => OnMoved.InvokeAsync((item, to)), nameof(OnMoved));
        }
        finally
        {
            moving.Remove(item);
        }
    }

    private static bool Same(TColumn one, TColumn other) => EqualityComparer<TColumn>.Default.Equals(one, other);
}
