using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Lynxford.Blazor;

/// <summary>
/// A text with what the user searches for marked in it: <c>&lt;LynxHighlight Text="@order.Customer" Find="@search" /&gt;</c>. A
/// <see cref="LynxTable{T}"/> does it by itself in the columns that show a <c>Value</c>.
/// </summary>
public sealed class LynxHighlight : ComponentBase
{
    /// <summary>The text.</summary>
    [Parameter, EditorRequired] public string? Text { get; set; }

    /// <summary>What to mark: each word of it, wherever it occurs, in capitals or not.</summary>
    [Parameter, EditorRequired] public string? Find { get; set; }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var words = Find?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [];
        if (string.IsNullOrEmpty(Text) || words.Length == 0)
        {
            builder.AddContent(0, Text);
            return;
        }
        // The longer word first, or "an" would take a part of "anna".
        var any = string.Join('|', words.OrderByDescending(w => w.Length).Select(Regex.Escape));
        var from = 0;
        foreach (var found in Regex.EnumerateMatches(Text, any, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
        {
            builder.AddContent(1, Text[from..found.Index]);
            builder.OpenElement(2, "mark");
            builder.AddAttribute(3, "class", "lynx-mark");
            from = found.Index + found.Length;
            builder.AddContent(4, Text[found.Index..from]);
            builder.CloseElement();
        }
        builder.AddContent(5, Text[from..]);
    }
}
