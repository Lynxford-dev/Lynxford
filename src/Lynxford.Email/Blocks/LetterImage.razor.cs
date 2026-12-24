using Microsoft.AspNetCore.Components;

namespace Lynxford.Email;

/// <summary>A picture inside the letter. Make the file twice as large as it is shown: phones have sharp screens.</summary>
public sealed partial class LetterImage : ComponentBase
{
    [CascadingParameter] private LetterTheme Theme { get; set; } = default!;

    [CascadingParameter] private LetterPictures Pictures { get; set; } = default!;

    /// <summary>The file.</summary>
    [Parameter, EditorRequired] public LetterPicture Picture { get; set; } = default!;

    /// <summary>What is written in its place when pictures are off, and in the plain-text part.</summary>
    [Parameter, EditorRequired] public string Alt { get; set; } = "";

    /// <summary>The width in pixels.</summary>
    [Parameter, EditorRequired] public int Width { get; set; }

    /// <summary>The height in pixels.</summary>
    [Parameter, EditorRequired] public int Height { get; set; }

    /// <summary>More CSS for the picture, written after the block's own: <c>border-radius:10px;</c>.</summary>
    [Parameter] public string? Style { get; set; }
}
