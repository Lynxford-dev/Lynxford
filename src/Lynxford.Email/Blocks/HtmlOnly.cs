using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Lynxford.Email;

/// <summary>What only the drawn letter needs; its plain-text part leaves it out.</summary>
public sealed class HtmlOnly : ComponentBase
{
    [CascadingParameter] private LetterFormat Format { get; set; }

    /// <summary>The content.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (Format == LetterFormat.Html) builder.AddContent(0, ChildContent);
    }
}
