using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Lynxford.Blazor;

/// <summary>
/// A number: <c>int</c>, <c>decimal</c> and the like, or nullable for a field that may stay empty. Both <c>1,5</c> and
/// <c>1.5</c> are one and a half, spaces between thousands are allowed; <c>1,234</c> is refused where it means a thousand. The limits are the validator's rules: a number out
/// of range is shown as typed, with an error, never changed behind the user's back.
/// </summary>
/// <typeparam name="T">The number's type.</typeparam>
public sealed partial class LynxNumberField<T> : LynxTextInput<T>
{
    private string? typed;

    [Inject] private LynxTexts Texts { get; set; } = default!;

    /// <summary>How the number is shown while it is not being edited: <c>N2</c> gives <c>1 234,50</c>.</summary>
    [Parameter] public string? Format { get; set; }

    /// <summary>
    /// For a total that follows the digits: the value also comes when the user stops typing for a moment. The text is put
    /// into <see cref="Format"/> only when the user leaves the field.
    /// </summary>
    [Parameter] public bool Live { get; set; }

    private string? Text => Unreadable is null && !IsBeingTyped ? Show(Value) : typed;

    // Rewriting "12," as "12" would take the comma away from under the cursor.
    private bool IsBeingTyped => Live && typed is not null && NumberText.TryRead<T>(typed, out var value) && Same(value, Value);

    // Only a live field has something to do on leaving; the others do not call the server for it.
    private EventCallback<FocusEventArgs> Leaving => Live ? EventCallback.Factory.Create<FocusEventArgs>(this, Leave) : default;

    private void Leave()
    {
        if (Unreadable is null) typed = null;
    }

    private Task ReadAsync(string? text)
    {
        typed = text;
        if (NumberText.IsUnclear(text, Texts.Culture)) return RejectAsync(Texts.UnclearNumber);
        return NumberText.TryRead<T>(text, out var value) ? SetAsync(value) : RejectAsync(Texts.NotANumber);
    }

    private string? Show(T? value)
    {
        // A space between thousands in every language: a comma there could not be told from a decimal one when read back.
        var format = (NumberFormatInfo)Texts.Culture.NumberFormat.Clone();
        format.NumberGroupSeparator = "\u00a0";
        return (value as IFormattable)?.ToString(Format, format);
    }
}
