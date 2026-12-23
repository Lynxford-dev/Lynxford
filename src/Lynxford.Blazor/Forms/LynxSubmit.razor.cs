using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// Sends the form. Never disabled for an empty field: a click shows what is missing, and a disabled button would
/// swallow the click of someone who has just typed the last field. While saving, more clicks are ignored.
/// </summary>
public sealed partial class LynxSubmit : LynxFormPart
{
    /// <summary>What the button says.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Small enough for a table row or a toolbar.</summary>
    [Parameter] public bool Dense { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes of the button.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }
}
