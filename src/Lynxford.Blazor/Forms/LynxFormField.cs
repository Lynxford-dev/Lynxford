using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// A place where the errors of one field are shown. Inside a <see cref="LynxForm"/> they come from the operation; a field
/// outside a form (a search box, a row of a list) works too and shows only what it cannot read itself.
/// </summary>
public abstract class LynxFormField : ComponentBase, IDisposable
{
    private LynxForm? joined;

    [CascadingParameter] private LynxForm? Around { get; set; }
    [CascadingParameter] internal LynxFormSection? Section { get; set; }

    /// <summary>
    /// The operation's property this field fills: <c>() => command.AssigneeIds</c>, or <c>(SaveTask o) => o.Input.Title</c>
    /// when the page has no operation at hand. A field bound to the operation itself does not need it.
    /// </summary>
    [Parameter] public LambdaExpression? For { get; set; }

    /// <summary>The field's name for the user: above it, and in the list of fields to correct.</summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>The field stands inside the form but is the page's own, such as a search box: the operation never sees it.</summary>
    [Parameter] public bool PageOnly { get; set; }

    /// <summary>The HTML id of the element the form moves the focus to; one of its own when left out.</summary>
    [Parameter] public string Id { get; set; } = $"lynx-{Guid.NewGuid():N}";

    /// <summary>The form that checks and sends this field; null when there is none.</summary>
    internal LynxForm? Form => PageOnly ? null : Around;

    /// <summary>The operation's property, as its errors name it.</summary>
    internal string Path { get; private set; } = "";

    /// <summary>What was typed has no value ("abc" for a number), so no rule of the operation can speak about it.</summary>
    internal string? Unreadable { get; private protected set; }

    /// <summary>What the page binds the field to; null when it binds nothing.</summary>
    protected virtual LambdaExpression? BoundTo => null;

    /// <summary>The message to show, or null.</summary>
    protected internal string? Error => Unreadable ?? Form?.ErrorOf(this);

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (joined != Form)
        {
            Leave();
            joined = Form;
            joined?.Add(this);
            if (joined is not null) joined.Changed += StateHasChanged;
        }
        if (Form is null) return;
        Path = FieldPath.Of(For ?? BoundTo) ?? throw new InvalidOperationException(
            $"{GetType().Name} \"{Label}\" does not know which property of the operation it fills. Bind it to the operation, " +
            $"name the property ({nameof(For)}=\"(SaveNote o) => o.Title\"), or say it is not sent: {nameof(PageOnly)}.");
    }

    /// <summary>The page has put another value in: what could not be read is gone from the screen too.</summary>
    internal virtual void Forget() => Unreadable = null;

    /// <summary>The form is about to be sent, with Enter perhaps and the focus still here: hand over what is typed.</summary>
    internal virtual Task FinishAsync() => Task.CompletedTask;

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Leaves the form.</summary>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing) Leave();
    }

    private void Leave()
    {
        if (joined is null) return;
        joined.Changed -= StateHasChanged;
        joined.Remove(this);
        joined = null;
    }
}
