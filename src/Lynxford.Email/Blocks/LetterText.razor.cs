using Microsoft.AspNetCore.Components;

namespace Lynxford.Email;

/// <summary>A paragraph. <c>&lt;strong&gt;</c>, <c>&lt;br /&gt;</c> and <see cref="LetterLink"/> work inside.</summary>
public sealed partial class LetterText : ComponentBase
{
    [CascadingParameter] private LetterTheme Theme { get; set; } = default!;

    /// <summary>Small and grey: a note.</summary>
    [Parameter] public bool Muted { get; set; }

    /// <summary>In the middle.</summary>
    [Parameter] public bool Center { get; set; }

    /// <summary>The text.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
