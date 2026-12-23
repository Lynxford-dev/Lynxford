using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// A column of a <see cref="LynxTable{T}"/>: a text (<c>Value="o => o.Customer"</c>) or any markup
/// (<c>&lt;LynxColumn Title="Status"&gt;@context.Status&lt;/LynxColumn&gt;</c>). Inside another component (<c>AuthorizeView</c>, one of the
/// app's own) it comes after the other columns; for a place of its own put an <c>@if</c> around it instead.
/// </summary>
/// <typeparam name="T">The row; taken from the table.</typeparam>
public sealed class LynxColumn<T> : ComponentBase, IDisposable
{
    [Inject] private LynxTexts Texts { get; set; } = default!;
    [CascadingParameter] private LynxTable<T> Table { get; set; } = default!;

    /// <summary>The header.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>What the cell shows when there is no markup, and what rows in memory are sorted by.</summary>
    [Parameter] public Func<T, object?>? Value { get; set; }

    /// <summary>How to write the value: <c>N2</c>, <c>d</c>.</summary>
    [Parameter] public string? Format { get; set; }

    /// <summary>A click on the header sorts. The name is what the operation gets in <see cref="LynxTableQuery.Sort"/>.</summary>
    [Parameter] public string? Sort { get; set; }

    /// <summary>To the right edge: numbers.</summary>
    [Parameter] public bool End { get; set; }

    /// <summary>A CSS width.</summary>
    [Parameter] public string? Width { get; set; }

    /// <summary>CSS classes of the header and the cells.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>Beside the title: a <see cref="LynxFilter{T}"/>.</summary>
    [Parameter] public RenderFragment? Header { get; set; }

    /// <summary>The cell.</summary>
    [Parameter] public RenderFragment<T>? ChildContent { get; set; }

    /// <summary>Inside another component, so it comes when the other columns are already drawn.</summary>
    internal bool Late { get; set; }

    internal string CellClass => $"{(End ? "lynx-end" : "")} {Class}";

    /// <inheritdoc />
    protected override void OnParametersSet() => Table.Add(this);

    /// <inheritdoc />
    public void Dispose() => Table.Remove(this);

    internal RenderFragment Cell(T row, string? find) => ChildContent?.Invoke(row) ?? (builder =>
    {
        builder.OpenComponent<LynxHighlight>(0);
        builder.AddComponentParameter(1, nameof(LynxHighlight.Text), TextOf(Value?.Invoke(row)));
        builder.AddComponentParameter(2, nameof(LynxHighlight.Find), find);
        builder.CloseComponent();
    });

    private string? TextOf(object? value) =>
        value is IFormattable formattable ? formattable.ToString(Format, Texts.Culture) : value?.ToString();
}
