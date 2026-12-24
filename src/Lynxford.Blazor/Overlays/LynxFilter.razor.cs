using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>Above a list: a button that opens the values to filter it by. Nothing ticked means no filter.</summary>
/// <typeparam name="T">The type of one value.</typeparam>
public sealed partial class LynxFilter<T> : ComponentBase
{
    [Inject] private PageGuard Guard { get; set; } = default!;

    /// <summary>What is filtered: "Status".</summary>
    [Parameter, EditorRequired] public string Label { get; set; } = "";

    /// <summary>Only a funnel, for the header of a table; it is coloured while something is ticked.</summary>
    [Parameter] public bool Compact { get; set; }

    /// <summary>The values to tick.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<LynxOption<T>> Options { get; set; } = [];

    /// <summary>The ticked ones: <c>@bind-Selected</c>.</summary>
    [Parameter] public IReadOnlyList<T> Selected { get; set; } = [];

    /// <summary>Set by <c>@bind-Selected</c>.</summary>
    [Parameter] public EventCallback<IReadOnlyList<T>> SelectedChanged { get; set; }

    /// <summary>It is shown, but cannot be pressed.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>Small enough for a table row or a toolbar.</summary>
    [Parameter] public bool Dense { get; set; }

    /// <summary>CSS classes of the button.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes of the button.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    private async Task ChooseAsync(IReadOnlyList<T> values) => await Guard.RunAsync(() => SelectedChanged.InvokeAsync(values), nameof(SelectedChanged));

    private bool Has(T value) => Selected.Contains(value);

    private Task ToggleAsync(T value) => ChooseAsync(
        Has(value) ? [.. Selected.Where(v => !EqualityComparer<T>.Default.Equals(v, value))] : [.. Selected, value]);
}
