using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// One line of text, or several. The value reaches the page when the user leaves the field, not on every key. Any other
/// HTML attribute (<c>maxlength</c>, <c>placeholder</c>, <c>disabled</c>, <c>type="email"</c>) goes to the input itself.
/// </summary>
public sealed partial class LynxTextField : LynxFormField
{
    /// <summary>The text.</summary>
    [Parameter] public string? Value { get; set; }

    /// <summary>Set by <c>@bind-Value</c>.</summary>
    [Parameter] public EventCallback<string?> ValueChanged { get; set; }

    /// <summary>Set by <c>@bind-Value</c>; tells the form which property the field fills.</summary>
    [Parameter] public Expression<Func<string?>>? ValueExpression { get; set; }

    /// <summary>Marks the label. Whether the field may be empty is the validator's rule.</summary>
    [Parameter] public bool Required { get; set; }

    /// <summary>More than one makes it a text area this many lines tall.</summary>
    [Parameter] public int Lines { get; set; } = 1;

    /// <summary>CSS classes of the whole field.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes of the input.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    internal override string? BoundPath => FieldPath.Of(ValueExpression);

    private string ErrorId => $"{Id}-error";

    private async Task SetAsync(string? value)
    {
        await ValueChanged.InvokeAsync(value);
        await Form.FieldChangedAsync(this);
    }
}
