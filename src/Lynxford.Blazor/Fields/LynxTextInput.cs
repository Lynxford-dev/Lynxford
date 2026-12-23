using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// The base of a field the user types in. Only such an input can be read-only: HTML has nothing of the kind for a list or a
/// tick, there it is <see cref="LynxField.Disabled"/>.
/// </summary>
/// <typeparam name="T">The value's type.</typeparam>
public abstract class LynxTextInput<T> : LynxInput<T>
{
    /// <summary>The value can be selected and copied, but not changed.</summary>
    [Parameter] public bool ReadOnly { get; set; }

    /// <inheritdoc />
    protected override IReadOnlyDictionary<string, object> Control =>
        ReadOnly ? new Dictionary<string, object>(base.Control) { ["readonly"] = true } : base.Control;

    // The browser keeps the keyboard out of the input, but not the mouse out of the list or the calendar beside it.
    private protected bool Locked => Disabled || ReadOnly;
}
