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

    /// <summary>What to mark, wherever it occurs, in capitals or not.</summary>
    [Parameter, EditorRequired] public string? Find { get; set; }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var find = Find?.Trim();
        if (string.IsNullOrEmpty(Text) || string.IsNullOrEmpty(find))
        {
            builder.AddContent(0, Text);
            return;
        }
        var from = 0;
        for (var at = Next(from); at >= 0; at = Next(from))
        {
            builder.AddContent(1, Text[from..at]);
            builder.OpenElement(2, "mark");
            builder.AddAttribute(3, "class", "lynx-mark");
            builder.AddContent(4, Text.Substring(at, find.Length));
            builder.CloseElement();
            from = at + find.Length;
        }
        builder.AddContent(5, Text[from..]);

        int Next(int start) => Text.IndexOf(find, start, StringComparison.OrdinalIgnoreCase);
    }
}
