using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// One line of text, or several. The value reaches the page when the user leaves the field, not on every key. Any other
/// HTML attribute (<c>maxlength</c>, <c>placeholder</c>, <c>disabled</c>, <c>type="email"</c>) goes to the input itself.
/// </summary>
public sealed partial class LynxTextField : LynxInput<string>
{
    /// <summary>More than one makes it a text area this many lines tall.</summary>
    [Parameter] public int Lines { get; set; } = 1;

    private string ErrorId => $"{Id}-error";
}
