using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>A place in a <see cref="LynxForm"/> where the errors of one field are shown.</summary>
public abstract class LynxFormField : LynxFormPart
{
    [CascadingParameter] internal LynxFormSection? Section { get; set; }

    /// <summary>
    /// The operation's property this field fills, such as <c>AssigneeIds</c> or <c>Contacts[1].Email</c>. A bound field
    /// needs it only when its name on the page differs from the operation's.
    /// </summary>
    [Parameter] public string? For { get; set; }

    /// <summary>The field's name for the user: above it, and in the list of fields to correct.</summary>
    [Parameter] public string? Label { get; set; }

    internal string Id { get; } = $"lynx-{Guid.NewGuid():N}";

    /// <summary>The path the page binds the field to; null when it binds nothing.</summary>
    internal virtual string? BoundPath => null;

    /// <summary>The message to show, or null.</summary>
    protected string? Error => Form.ErrorOf(this);

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        base.OnInitialized();
        Form.Add(this);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            Form?.Remove(this);
    }

    /// <summary>How surely an error at <paramref name="path"/> is this field's; 0 is not at all.</summary>
    internal int MatchOf(string path) =>
        For is not null ? (FieldPath.IsNamed(For, path) ? int.MaxValue : 0)
        : BoundPath is { } bound ? FieldPath.Match(bound, path)
        : 0;
}
