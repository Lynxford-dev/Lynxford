using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>An icon as big as the text around it and of the same colour.</summary>
public sealed partial class LynxIcon : ComponentBase
{
    /// <summary>
    /// What stands inside a 24×24 <c>&lt;svg&gt;</c>: <c>&lt;path d="…" /&gt;</c>. The Material icon sets come in this form.
    /// It is written into the page as it is, so it must come from the app's code, never from a user.
    /// </summary>
    [Parameter, EditorRequired] public string Icon { get; set; } = "";

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }
}
