using Microsoft.AspNetCore.Components;

namespace Lynxford.Email;

/// <summary>A row of the letter with a distance after it: what the other blocks are built on, and the app's own.</summary>
public sealed partial class LetterBlock : ComponentBase
{
    [CascadingParameter] private LetterTheme Theme { get; set; } = default!;

    /// <summary>In the middle.</summary>
    [Parameter] public bool Center { get; set; }

    /// <summary>The distance to the next block, in pixels.</summary>
    [Parameter] public int Space { get; set; } = 20;

    /// <summary>More CSS for the cell, written after the block's own.</summary>
    [Parameter] public string? Style { get; set; }

    /// <summary>The content.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
