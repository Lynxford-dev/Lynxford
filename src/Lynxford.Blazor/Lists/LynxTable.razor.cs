using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web.Virtualization;

namespace Lynxford.Blazor;

/// <summary>
/// A table: <see cref="LynxColumn{T}"/>s in the markup, rows from memory (<see cref="Rows"/>) or found by an operation as the user
/// scrolls (<see cref="Operation"/>). The box scrolls by itself under a header that stays; its height is
/// <c>--lynx-table-height</c>.
/// </summary>
/// <typeparam name="T">The row.</typeparam>
public sealed partial class LynxTable<T> : ComponentBase
{
    // From here on only the rows in sight are drawn, and all have to be of one height.
    private const int Many = 200;

    private readonly List<LynxColumn<T>> columns = [];
    private Virtualize<T>? virtualize;
    private IMessage? asked;
    private Failure? failure;
    private bool loading;
    private string? sort;
    private bool descending;
    private int total;

    [Inject] private SafeSender Sender { get; set; } = default!;

    /// <summary>All the rows, when they are in memory.</summary>
    [Parameter] public IReadOnlyList<T>? Rows { get; set; }

    /// <summary>
    /// Finds the rows in sight: <c>Operation="q => new FindOrders(search, statuses, q.Sort, q.Descending, q.Skip, q.Take)"</c>.
    /// When the search or a filter in it changes, the table asks again by itself.
    /// </summary>
    [Parameter] public Func<LynxTableQuery, IQuery<Result<PagedList<T>>>>? Operation { get; set; }

    /// <summary>What tells one row from another: <c>o => o.Id</c>.</summary>
    [Parameter, EditorRequired] public Func<T, object> Key { get; set; } = default!;

    /// <summary>The <see cref="LynxColumn{T}"/>s.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Buttons and a <see cref="LynxMenu"/> at the end of each row.</summary>
    [Parameter] public RenderFragment<T>? RowActions { get; set; }

    /// <summary>Under the table; gets the number of rows found.</summary>
    [Parameter] public RenderFragment<int>? Footer { get; set; }

    /// <summary>A click on a row, or Enter.</summary>
    [Parameter] public EventCallback<T> OnRowClick { get; set; }

    /// <summary>CSS classes of a row.</summary>
    [Parameter] public Func<T, string?>? RowClass { get; set; }

    /// <summary>The ticked rows. <c>@bind-Selected</c> adds a column of ticks.</summary>
    [Parameter] public IReadOnlyList<T> Selected { get; set; } = [];

    /// <summary>Set by <c>@bind-Selected</c>.</summary>
    [Parameter] public EventCallback<IReadOnlyList<T>> SelectedChanged { get; set; }

    /// <summary>The column to sort by at first: its <see cref="LynxColumn{T}.Sort"/>.</summary>
    [Parameter] public string? SortedBy { get; set; }

    /// <summary>At first from the largest.</summary>
    [Parameter] public bool Descending { get; set; }

    /// <summary>The first column stays in sight while the rest scrolls sideways.</summary>
    [Parameter] public bool PinFirst { get; set; }

    /// <summary>The height of a row in pixels, for the rows not drawn yet. Needed when the app changes it.</summary>
    [Parameter] public float RowHeight { get; set; } = 45;

    /// <summary>CSS classes. <c>lynx-dense</c> makes the rows lower.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes of the table.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    private int Width => columns.Count + (SelectedChanged.HasDelegate ? 1 : 0) + (RowActions is null ? 0 : 1);

    /// <summary>Asks the operation again, after a change. The rows stay on the screen meanwhile.</summary>
    public async Task ReloadAsync()
    {
        // After a failure there is no list to refresh: it is drawn anew and asks by itself.
        var broken = failure is not null;
        failure = null;
        if (!broken && virtualize is not null) await virtualize.RefreshDataAsync();
        StateHasChanged();
    }

    /// <inheritdoc />
    protected override void OnInitialized() => (sort, descending) = (SortedBy, Descending);

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        if (Rows is null == Operation is null)
            throw new InvalidOperationException($"{nameof(LynxTable<>)} needs either {nameof(Rows)} or {nameof(Operation)}.");
        if (Rows is not null) total = Rows.Count;
        return AskAgainAsync();
    }

    internal void Add(LynxColumn<T> column) => columns.Add(column);

    // The same question for no rows at all: equal to the last one unless a filter or the order has changed.
    private Task AskAgainAsync()
    {
        var question = Operation?.Invoke(new(sort, descending, 0, 0));
        if (Equals(question, asked)) return Task.CompletedTask;
        asked = question;
        return ReloadAsync();
    }

    private Task SortAsync(string column)
    {
        descending = sort == column && !descending;
        sort = column;
        return AskAgainAsync();
    }

    private async ValueTask<ItemsProviderResult<T>> FindAsync(ItemsProviderRequest request)
    {
        loading = true;
        StateHasChanged();
        Result result;
        try
        {
            result = await Sender.SendAsync(Operation!(new(sort, descending, request.StartIndex, request.Count)), request.CancellationToken);
        }
        catch (OperationCanceledException) when (request.CancellationToken.IsCancellationRequested)
        {
            // The user has scrolled on. Virtualize takes this for an error unless the exception carries its own token.
            throw new OperationCanceledException(request.CancellationToken);
        }
        loading = false;
        failure = result.Failure;
        var found = result.IsSuccess ? ((Result<PagedList<T>>)result).Value! : new([], 0);
        total = found.Total;
        StateHasChanged();
        return new(found.Items, found.Total);
    }

    private List<T> Sorted()
    {
        var by = sort is null ? null : columns.Find(c => c.Sort == sort)?.Value;
        return by is null ? [.. Rows!] : descending ? [.. Rows!.OrderByDescending(by)] : [.. Rows!.OrderBy(by)];
    }

    private bool Has(T row) => Selected.Any(s => Key(s).Equals(Key(row)));

    private Task SelectAsync(T row) =>
        SelectedChanged.InvokeAsync(Has(row) ? [.. Selected.Where(s => !Key(s).Equals(Key(row)))] : [.. Selected, row]);

    private async Task SelectAllAsync(ChangeEventArgs e)
    {
        if (e.Value is not true)
        {
            await SelectedChanged.InvokeAsync([]);
            return;
        }
        var all = Rows;
        if (Operation is not null)
        {
            var result = await Sender.SendAsync(Operation(new(sort, descending, 0, total)));
            failure = result.Failure;
            if (!result.IsSuccess) return;
            all = ((Result<PagedList<T>>)result).Value!.Items;
        }
        await SelectedChanged.InvokeAsync(all!);
    }
}
