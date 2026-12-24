using Mediator;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web.Virtualization;

namespace Lynxford.Blazor;

/// <summary>
/// A table: <see cref="LynxColumn{T}"/>s in the markup, rows from memory (<see cref="Rows"/>) or found by an operation
/// (<see cref="Operation"/>), by pages of <see cref="PageSize"/>, or with <see cref="Virtual"/> as one long list. The box scrolls by
/// itself under a header that stays; it is <c>--lynx-table-height</c> high, or with <see cref="Fill"/> as high as the page lets it.
/// </summary>
/// <typeparam name="T">The row.</typeparam>
public sealed partial class LynxTable<T> : ComponentBase, IDisposable
{
    private readonly List<LynxColumn<T>> columns = [];
    private List<LynxColumn<T>> before = [];
    private HashSet<object> ticked = [];
    private Virtualize<T>? virtualize;
    private bool answered;
    private CancellationTokenSource? running;
    private IReadOnlyList<T> found = [];
    private int page;
    private int shownPage;
    private (IMessage?, int)? asked;
    private bool collecting;
    private Failure? failure;
    private bool loading;
    private string? sort;
    private bool descending;
    private int total;

    [Inject] private SafeSender Sender { get; set; } = default!;
    [Inject] private PageGuard Guard { get; set; } = default!;
    [Inject] private LynxTexts Texts { get; set; } = default!;

    /// <summary>All the rows, when they are in memory.</summary>
    [Parameter] public IReadOnlyList<T>? Rows { get; set; }

    /// <summary>
    /// Finds the rows to show: <c>Operation="q => new FindOrders(search, statuses, q.Sort, q.Descending, q.Skip, q.Take)"</c>.
    /// When the search or a filter in it changes, the table asks again by itself. A list inside is compared by reference: pass the one
    /// the page keeps, a new copy at every drawing (<c>[.. statuses]</c>) would ask again and go back to the first page each time.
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

    /// <summary>How many rows are on a page. The pager appears when there are more.</summary>
    [Parameter] public int PageSize { get; set; } = 50;

    /// <summary>
    /// One long list instead of pages: only the rows in sight are drawn and asked for. For thousands of rows that the user
    /// scrolls through; all of them have to be of one height (<see cref="RowHeight"/>).
    /// </summary>
    [Parameter] public bool Virtual { get; set; }

    /// <summary>What the user searches for: it is marked in the columns that show a <c>Value</c>.</summary>
    [Parameter] public string? Highlight { get; set; }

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

    /// <summary>With <see cref="Virtual"/>: the height of a row in pixels, for the rows not drawn yet.</summary>
    [Parameter] public float RowHeight { get; set; } = 45;

    /// <summary>Lower rows.</summary>
    [Parameter] public bool Dense { get; set; }

    /// <summary>As high as its parent, which needs a height or is a flex column.</summary>
    [Parameter] public bool Fill { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes of the table.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    private int Width => columns.Count + (SelectedChanged.HasDelegate ? 1 : 0) + (RowActions is null ? 0 : 1);

    /// <summary>Asks the operation again, after a change. The rows stay on the screen meanwhile.</summary>
    public async Task ReloadAsync()
    {
        if (!Virtual && Operation is not null)
        {
            await LoadPageAsync();
            return;
        }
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
        if (PageSize < 1) throw new InvalidOperationException($"{nameof(LynxTable<>)}: {nameof(PageSize)} is at least 1, not {PageSize}.");
        ticked = [.. Selected.Select(Key)];
        if (Rows is not null)
        {
            total = Rows.Count;
            shownPage = page = Math.Min(page, LastPage);
        }
        return AskAgainAsync();
    }

    // Blazor does not draw again a column whose parameters are all plain texts, so it does not add itself either.
    private void Collect()
    {
        before = [.. columns];
        columns.RemoveAll(c => !c.Late);
        collecting = true;
    }

    // Those that stayed silent are still there: each goes back behind the one it stood behind.
    private void Collected()
    {
        collecting = false;
        for (var i = 0; i < before.Count; i++)
            if (!columns.Contains(before[i]))
                columns.Insert(i == 0 ? 0 : columns.IndexOf(before[i - 1]) + 1, before[i]);
    }

    internal void Add(LynxColumn<T> column)
    {
        if (columns.Contains(column)) return;
        column.Late = !collecting;
        var late = columns.FindIndex(c => c.Late);
        columns.Insert(collecting && late >= 0 ? late : columns.Count, column);
        if (column.Late) StateHasChanged();
    }

    internal void Remove(LynxColumn<T> column)
    {
        before.Remove(column);
        if (columns.Remove(column) && column.Late) StateHasChanged();
    }

    // The same question for no rows at all: equal to the last one unless a filter, the order or the size of a page has changed.
    private Task AskAgainAsync()
    {
        if (Operation is null) return Task.CompletedTask;
        (IMessage?, int) question = (Operation(new(sort, descending, 0, 0)), Virtual ? 0 : PageSize);
        if (question.Equals(asked)) return Task.CompletedTask;
        asked = question;
        page = 0;
        return ReloadAsync();
    }

    private int LastPage => Math.Max(0, (total - 1) / PageSize);

    private Task TurnAsync(int to)
    {
        // Two quick clicks on "next" may lead past the end.
        page = Math.Clamp(to, 0, LastPage);
        if (Operation is not null) return LoadPageAsync();
        shownPage = page;
        return Task.CompletedTask;
    }

    private async Task LoadPageAsync()
    {
        var before = running;
        using var mine = running = new CancellationTokenSource();
        var ct = mine.Token;
        if (before is not null) await before.CancelAsync();
        loading = true;
        StateHasChanged();
        try
        {
            var result = await Sender.SendAsync(Operation!(new(sort, descending, page * PageSize, PageSize)), ct);
            // An answer to the previous question may come after the next one was asked.
            if (mine != running) return;
            Take(result);
            shownPage = page;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return;
        }
        finally
        {
            if (mine == running) running = null;
        }
        // The last row of the last page was deleted. After a failure nothing is known: the page stays, to be tried again.
        if (failure is null && found.Count == 0 && page > LastPage)
        {
            page = LastPage;
            await LoadPageAsync();
        }
        StateHasChanged();
    }

    private void Take(Result result)
    {
        loading = false;
        answered = true;
        failure = result.Failure;
        (found, total) = result.IsSuccess ? ((Result<PagedList<T>>)result).Value! : new([], 0);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        running?.Cancel();
        running?.Dispose();
        running = null;
    }

    private Task SortAsync(string column)
    {
        descending = sort == column && !descending;
        sort = column;
        if (Operation is null) shownPage = page = 0;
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
            // A handler that does not look at the token answers all the same, to a question nobody asks any more.
            request.CancellationToken.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException) when (request.CancellationToken.IsCancellationRequested)
        {
            // The user has scrolled on. Virtualize takes this for an error unless the exception carries its own token.
            throw new OperationCanceledException(request.CancellationToken);
        }
        Take(result);
        StateHasChanged();
        return new(found, total);
    }

    private List<T> Sorted()
    {
        var by = sort is null ? null : columns.Find(c => c.Sort == sort)?.Value;
        return by is null ? [.. Rows!] : descending ? [.. Rows!.OrderByDescending(by, InOrder)] : [.. Rows!.OrderBy(by, InOrder)];
    }

    // Texts in the order of the page's language, not of the server's.
    private Comparer<object?> InOrder => Comparer<object?>.Create((one, other) => one is string a && other is string b
        ? Texts.Culture.CompareInfo.Compare(a, b)
        : Comparer<object?>.Default.Compare(one, other));

    // After another filter there may be more ticks than rows, on rows that are not shown.
    private bool AllTicked => total > 0 && Selected.Count >= total && (Rows ?? found).All(Has);

    private bool Has(T row) => ticked.Contains(Key(row));

    private Task SelectAsync(T row) =>
        ChooseAsync(Has(row) ? [.. Selected.Where(s => !Key(s).Equals(Key(row)))] : [.. Selected, row]);

    private async Task ChooseAsync(IReadOnlyList<T> rows) => await Guard.RunAsync(() => SelectedChanged.InvokeAsync(rows), nameof(SelectedChanged));

    private async Task SelectAllAsync(ChangeEventArgs e)
    {
        if (e.Value is not true)
        {
            await ChooseAsync([]);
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
        await ChooseAsync(all!);
    }
}
