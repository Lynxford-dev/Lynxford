using System.Globalization;
using Microsoft.AspNetCore.Components;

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

    private string? Text => Unreadable is null ? Show(Value) : typed;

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
