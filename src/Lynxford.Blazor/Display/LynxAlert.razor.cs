using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>A message that stays on the page.</summary>
public sealed partial class LynxAlert : ComponentBase
{
    /// <summary>What it is about.</summary>
    [Parameter] public LynxTone Tone { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>The message.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }
}
