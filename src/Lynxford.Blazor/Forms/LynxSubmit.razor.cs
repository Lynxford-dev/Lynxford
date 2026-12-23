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

    /// <summary>HTML attributes of the button, <c>class</c> first of all.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }
}
