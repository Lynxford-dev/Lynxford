using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// The base of every field that holds a value, the app's own included. The markup is the field's: it puts
/// <see cref="LynxFormField.Id"/> on the element that takes the focus and calls <see cref="SetAsync"/>.
/// </summary>
/// <typeparam name="T">The value's type.</typeparam>
public abstract class LynxInput<T> : LynxFormField
{
    /// <summary>The value.</summary>
    [Parameter] public T? Value { get; set; }

    /// <summary>Set by <c>@bind-Value</c>.</summary>
    [Parameter] public EventCallback<T?> ValueChanged { get; set; }

    /// <summary>Set by <c>@bind-Value</c>; tells the form which property of the operation the field fills.</summary>
    [Parameter] public Expression<Func<T?>>? ValueExpression { get; set; }

    /// <summary>Marks the label. Whether the field may be empty is the validator's rule.</summary>
    [Parameter] public bool Required { get; set; }

    /// <summary>CSS classes of the whole field.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>Any other HTML attribute; the field passes them to its input untouched.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    /// <inheritdoc />
    protected override LambdaExpression? BoundTo => ValueExpression;

    /// <summary>The user gave a new value: the page gets it, and the form checks the operation again.</summary>
    protected async Task SetAsync(T? value)
    {
        await ValueChanged.InvokeAsync(value);
        await Form.FieldChangedAsync(this);
    }
}
