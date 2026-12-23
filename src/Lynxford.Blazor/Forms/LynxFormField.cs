using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>A place in a <see cref="LynxForm"/> where the errors of one field are shown.</summary>
public abstract class LynxFormField : LynxFormPart
{
    [CascadingParameter] internal LynxFormSection? Section { get; set; }

    /// <summary>
    /// The operation's property this field fills: <c>() => command.AssigneeIds</c>, or <c>(SaveTask o) => o.Input.Title</c>
    /// when the page has no operation at hand. A field bound to the operation itself does not need it.
    /// </summary>
    [Parameter] public LambdaExpression? For { get; set; }

    /// <summary>The field's name for the user: above it, and in the list of fields to correct.</summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>The HTML id of the element the form moves the focus to.</summary>
    protected internal string Id { get; } = $"lynx-{Guid.NewGuid():N}";

    /// <summary>The operation's property, as its errors name it.</summary>
    internal string Path { get; private set; } = "";

    /// <summary>What the page binds the field to; null when it binds nothing.</summary>
    protected virtual LambdaExpression? BoundTo => null;

    /// <summary>The message to show, or null.</summary>
    protected string? Error => Form.ErrorOf(this);

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        base.OnInitialized();
        Form.Add(this);
    }

    /// <inheritdoc />
    protected override void OnParametersSet() =>
        Path = FieldPath.Of(For ?? BoundTo) ?? throw new InvalidOperationException(
            $"{GetType().Name} \"{Label}\" does not know which property of the operation it fills. Bind it to the operation, " +
            $"or name the property: {nameof(For)}=\"(SaveNote o) => o.Title\".");

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            Form?.Remove(this);
    }
}
