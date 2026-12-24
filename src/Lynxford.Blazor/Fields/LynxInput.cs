using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// The base of every field that holds a value, the app's own included. The markup is the field's: it wraps its input in
/// <see cref="LynxFieldFrame"/>, gives it <see cref="LynxField.Control"/>, and calls <see cref="SetAsync"/>.
/// </summary>
/// <typeparam name="T">The value's type.</typeparam>
public abstract class LynxInput<T> : LynxField
{
    private T? known;

    [Inject] private PageGuard Guard { get; set; } = default!;

    /// <summary>The value.</summary>
    [Parameter] public T? Value { get; set; }

    /// <summary>Set by <c>@bind-Value</c>.</summary>
    [Parameter] public EventCallback<T?> ValueChanged { get; set; }

    /// <summary>Set by <c>@bind-Value</c>; tells the form which property of the operation the field fills.</summary>
    [Parameter] public Expression<Func<T?>>? ValueExpression { get; set; }

    /// <summary>
    /// The input's <c>@key</c>. It changes when the browser shows something else than <see cref="Value"/> and Blazor, which
    /// compares only its own renders, would not notice: the input is then drawn anew.
    /// </summary>
    protected internal int Drawn { get; private set; }

    /// <inheritdoc />
    protected override LambdaExpression? BoundTo => ValueExpression;

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (Same(Value, known)) return;
        known = Value;
        Unreadable = null;
    }

    /// <summary>The user gave a new value: the page gets it, and the form checks the operation again.</summary>
    protected async Task SetAsync(T? value)
    {
        // The click or the text may have left the browser before it learned that the field is disabled now.
        if (Disabled)
        {
            Redraw();
            return;
        }
        if (Unreadable is null && Same(value, Value)) return;
        Unreadable = null;
        if (!await Guard.RunAsync(() => ValueChanged.InvokeAsync(value), nameof(ValueChanged))) return;
        if (Form is not null) await Form.FieldChangedAsync(this);
    }

    /// <summary>
    /// For an input that is not bound with <c>@bind</c>: as <see cref="SetAsync"/>, and when the page did not take the value,
    /// the input shows the page's one again.
    /// </summary>
    protected async Task SetOrRedrawAsync(T? value)
    {
        await SetAsync(value);
        // Blazor renders the page after this handler lets go, and only then is Value what the page has decided.
        await Task.Yield();
        if (!Taken(value, Value)) Redraw();
    }

    // Whether the page has kept what the user chose; a list may be kept as a copy.
    private protected virtual bool Taken(T? chosen, T? kept) => Same(chosen, kept);

    /// <summary>The user's choice is not taken: the input shows <see cref="Value"/> again.</summary>
    private protected void Redraw() => Drawn++;

    /// <summary>
    /// What was typed cannot be read as a <typeparamref name="T"/>. The page keeps the last good value, the user keeps the
    /// text and sees <paramref name="message"/>, and the form is not sent.
    /// </summary>
    protected async Task RejectAsync(string message)
    {
        Unreadable = message;
        if (Form is not null) await Form.FieldChangedAsync(this);
    }

    private protected static bool Same(T? one, T? other) => EqualityComparer<T?>.Default.Equals(one, other);

    internal override void Forget()
    {
        if (Unreadable is null) return;
        base.Forget();
        Drawn++;
    }
}
