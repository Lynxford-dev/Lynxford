using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>Turns the pages of a long list; not shown when everything fits on one.</summary>
public sealed partial class LynxPager : ComponentBase
{
    private (int, int)? corrected;

    /// <summary>The page on screen, from 0: <c>@bind-Page</c>.</summary>
    [Parameter] public int Page { get; set; }

    /// <summary>Set by <c>@bind-Page</c>.</summary>
    [Parameter] public EventCallback<int> PageChanged { get; set; }

    /// <summary>How many are on one page.</summary>
    [Parameter] public int PageSize { get; set; } = 50;

    /// <summary>How many there are in all.</summary>
    [Parameter, EditorRequired] public int Total { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        // The list has become shorter than the page on screen. Said once: a page that does not listen would be asked for ever.
        var last = Math.Max(0, (Total - 1) / Math.Max(1, PageSize));
        if (Page <= last || corrected == (Page, Total)) return Task.CompletedTask;
        corrected = (Page, Total);
        return PageChanged.InvokeAsync(last);
    }
}
