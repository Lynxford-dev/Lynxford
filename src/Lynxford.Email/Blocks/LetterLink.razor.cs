using Microsoft.AspNetCore.Components;

namespace Lynxford.Email;

/// <summary>A link in a text.</summary>
public sealed partial class LetterLink : ComponentBase
{
    [CascadingParameter] private LetterTheme Theme { get; set; } = default!;

    /// <summary>The whole address, with <c>https://</c>: a letter has no site of its own.</summary>
    [Parameter, EditorRequired] public string Url { get; set; } = "";

    /// <summary>The words; the address itself when there are none.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
