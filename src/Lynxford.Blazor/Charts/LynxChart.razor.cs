using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// Values one after another, in time as a rule: a filled line or bars from zero up, with round numbers on the axis and the value under the
/// pointer or the arrow keys. It takes the width it is given; <c>--lynx-chart</c> is its height. A negative value is drawn as zero.
/// </summary>
public sealed partial class LynxChart : ComponentBase
{
    private const int MostLabels = 8;
    private const int MostShortLabels = 16;
    private const int ShortLabel = 3;

    private readonly string id = $"lynx-{Guid.NewGuid():N}";
    private ChartScale scale = new(0, whole: false);
    private ChartPath path = ChartPath.Through([]);
    private int every = 1;
    private bool twoLines;
    private bool shortLabels;

    [Inject] private LynxTexts Texts { get; set; } = default!;

    /// <summary>What it shows, for a screen reader.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>The values, from left to right. An hour in which nothing was measured is an item without a value.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<LynxChartItem> Items { get; set; } = [];

    /// <summary>A line or bars.</summary>
    [Parameter] public LynxChartKind Kind { get; set; }

    /// <summary>How a value is written: <c>v => $"{v:0} ms"</c>.</summary>
    [Parameter] public Func<double, string>? Format { get; set; }

    /// <summary>A dashed line across: what should not be exceeded, or what is aimed at.</summary>
    [Parameter] public double? Limit { get; set; }

    /// <summary>What the dashed line is, written before its number.</summary>
    [Parameter] public string? LimitText { get; set; }

    /// <summary>What stands in its place when there is no value at all.</summary>
    [Parameter] public string? EmptyText { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        var values = Items.Select(i => i.Value).OfType<double>().ToList();
        scale = new(values.Append(Limit ?? 0).Max(), whole: values.TrueForAll(double.IsInteger));
        path = ChartPath.Through(
            [.. Items.Select((item, i) => item.Value is { } value ? ((i + 0.5) * 100 / Items.Count, scale.At(value)) : ((double, double)?)null)]);
        shortLabels = Items.All(i => (i.Tick ?? i.Label).Split('\n').All(line => line.Length <= ShortLabel));
        every = Math.Max(1, (int)Math.Ceiling(Items.Count / (double)(shortLabels ? MostShortLabels : MostLabels)));
        twoLines = Items.Any(i => i.Tick?.Contains('\n', StringComparison.Ordinal) is true);
    }

    private string Show(double value) => Format?.Invoke(value) ?? value.ToString("#,0.##", Texts.Culture);

    private string Height(double value) => string.Create(CultureInfo.InvariantCulture, $"--at:{scale.At(value):0.##}%");

    // The hint of the first and the last ones would hang out of the chart.
    private string? Edge(int i) => i < Items.Count / 5.0 ? "start" : i >= Items.Count * 4 / 5.0 ? "end" : null;
}
