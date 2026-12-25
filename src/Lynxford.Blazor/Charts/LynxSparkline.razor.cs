using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// A small line without an axis, to stand beside a number: where it came from. It is stretched between its lowest and its highest value,
/// so it shows the shape and not the size.
/// </summary>
public sealed partial class LynxSparkline : ComponentBase
{
    private ChartPath path = ChartPath.Through([]);

    /// <summary>What it shows, for a screen reader.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>The values, the latest last. Null is a gap.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<double?> Values { get; set; } = [];

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        var low = Values.Min() ?? 0;
        var range = (Values.Max() ?? 0) - low;
        var points = Values.Select((value, i) => value is { } v
            ? (Values.Count == 1 ? 50 : i * 100.0 / (Values.Count - 1), range == 0 ? 50 : (v - low) / range * 100)
            : ((double X, double Y)?)null).ToList();
        path = ChartPath.Through(points);
        // The latest known value has a dot; one between two gaps has it already.
        var end = points.FindLastIndex(p => p is not null);
        if (end > 0 && points[end - 1] is not null && points[end] is { } last) path = path with { Dots = path.Dots + ChartPath.Dot(last.X, last.Y) };
    }
}
