using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>One event of a <see cref="LynxTimeline"/>.</summary>
public sealed partial class LynxTimelineItem : ComponentBase
{
    /// <summary>What happened.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>When, as the user reads it: the app knows the time zone and how exact it is.</summary>
    [Parameter] public string? Time { get; set; }

    /// <summary>The colour of the dot. Grey when not given.</summary>
    [Parameter] public LynxTone? Tone { get; set; }

    /// <summary>It has not happened yet: the dot is empty.</summary>
    [Parameter] public bool Ahead { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>Anything more under the title and the time: a reason, a card, buttons.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }
}
