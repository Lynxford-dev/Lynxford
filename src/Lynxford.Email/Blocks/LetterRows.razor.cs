using Microsoft.AspNetCore.Components;

namespace Lynxford.Email;

/// <summary>A list of <see cref="LetterRow"/>s: what was ordered, who signed in and from where.</summary>
public sealed partial class LetterRows : ComponentBase
{
    private bool any;

    [CascadingParameter] private LetterTheme Theme { get; set; } = default!;

    /// <summary>The <see cref="LetterRow"/>s.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    // A line goes between rows, so the first one has none above it.
    internal bool TakeFirst() => !any && (any = true);
}
