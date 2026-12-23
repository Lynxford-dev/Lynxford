using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// One line of text, or several. The value reaches the page when the user leaves the field, not on every key. What HTML
/// already does is an attribute: <c>maxlength</c>, <c>type="password"</c>, <c>type="search"</c>, <c>list="groups"</c>.
/// </summary>
public sealed partial class LynxTextField : LynxTextInput<string>
{
    /// <summary>More than one makes it a text area this many lines tall.</summary>
    [Parameter] public int Lines { get; set; } = 1;

    /// <summary>
    /// For a search box: the value also comes when the user stops typing for a moment. The wait is in the browser, so the
    /// letters in between are never sent.
    /// </summary>
    [Parameter] public bool Live { get; set; }

    /// <summary>What stands at the right end of a one-line field: a button that generates a password, a unit.</summary>
    [Parameter] public RenderFragment? End { get; set; }
}
