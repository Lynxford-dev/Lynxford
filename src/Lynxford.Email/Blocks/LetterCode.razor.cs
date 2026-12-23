using Microsoft.AspNetCore.Components;

namespace Lynxford.Email;

/// <summary>A one-time code, large enough to read and copy.</summary>
public sealed partial class LetterCode : ComponentBase
{
    [CascadingParameter] private LetterTheme Theme { get; set; } = default!;

    /// <summary>The code.</summary>
    [Parameter, EditorRequired] public string Value { get; set; } = "";

    /// <summary>In the middle.</summary>
    [Parameter] public bool Center { get; set; }
}
