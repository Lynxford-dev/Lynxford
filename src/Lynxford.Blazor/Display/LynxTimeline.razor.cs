using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>What happened, one under another on a line: the history of a record, the way of a letter.</summary>
public sealed partial class LynxTimeline : ComponentBase
{
    /// <summary>The events, each a <see cref="LynxTimelineItem"/>, in the order they are read.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }
}
