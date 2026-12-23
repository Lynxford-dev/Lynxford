using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Lynxford.Email;

/// <summary>What only the plain-text part of the letter needs: a word where the drawn one has a picture.</summary>
public sealed class TextOnly : ComponentBase
{
    [CascadingParameter] private LetterFormat Format { get; set; }

    /// <summary>The content.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (Format == LetterFormat.Text) builder.AddContent(0, ChildContent);
    }
}
