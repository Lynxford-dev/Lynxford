using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// One whole cut into parts, with their names, amounts and percents below: how calls ended, orders by status. For up to five parts; put the
/// rest together as "other". A part without a tone is a step of the accent, so give them in an order that means something.
/// </summary>
public sealed partial class LynxShares : ComponentBase
{
    private const int Steps = 5;

    [Inject] private LynxTexts Texts { get; set; } = default!;

    /// <summary>What it shows, for a screen reader.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>The parts, from left to right.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<LynxChartItem> Items { get; set; } = [];

    /// <summary>How an amount is written.</summary>
    [Parameter] public Func<double, string>? Format { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    private string Show(LynxChartItem item) => Format?.Invoke(item.Value ?? 0) ?? (item.Value ?? 0).ToString("#,0.##", Texts.Culture);

    // Three failures among ten thousand calls are not 0%.
    private string Percent(LynxChartItem item)
    {
        var whole = Items.Sum(i => i.Value ?? 0);
        var share = whole > 0 ? (item.Value ?? 0) * 100 / whole : 0;
        return share is > 0 and < 1 ? "<1%" : share is > 99 and < 100 ? ">99%" : $"{share.ToString("0", Texts.Culture)}%";
    }

    private string Look(int i) => Items[i].Tone?.CssClass() ?? $"lynx-step--{Math.Min(i, Steps - 1)}";

    private static string Size(LynxChartItem item) => string.Create(CultureInfo.InvariantCulture, $"flex-grow:{item.Value:0.####}");
}
