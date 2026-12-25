using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// Names with a bar each, compared with the longest one: which operation takes the most time, who has the most work. It keeps the order it
/// is given.
/// </summary>
public sealed partial class LynxRanking : ComponentBase
{
    private double highest;

    [Inject] private LynxTexts Texts { get; set; } = default!;

    /// <summary>What it shows, for a screen reader.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>The names and their values, the first on top.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<LynxChartItem> Items { get; set; } = [];

    /// <summary>How a value is written.</summary>
    [Parameter] public Func<double, string>? Format { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet() => highest = Items.Max(i => i.Value) ?? 0;

    private string Size(LynxChartItem item) => string.Create(CultureInfo.InvariantCulture,
        $"--at:{(highest > 0 ? Math.Clamp((item.Value ?? 0) / highest, 0, 1) * 100 : 0):0.##}%");
}
