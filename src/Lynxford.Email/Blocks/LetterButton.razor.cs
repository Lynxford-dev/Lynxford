using Microsoft.AspNetCore.Components;

namespace Lynxford.Email;

/// <summary>What the reader is asked to do.</summary>
public sealed partial class LetterButton : ComponentBase
{
    [CascadingParameter] private LetterTheme Theme { get; set; } = default!;

    /// <summary>The whole address, with <c>https://</c>: a letter has no site of its own.</summary>
    [Parameter, EditorRequired] public string Url { get; set; } = "";

    /// <summary>Words before the bare address under the button: "The button does not open? Use this link:". None: no address.</summary>
    [Parameter] public string? Fallback { get; set; }

    /// <summary>In the middle.</summary>
    [Parameter] public bool Center { get; set; }

    /// <summary>The words on it.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
