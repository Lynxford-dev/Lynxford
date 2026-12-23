using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// A date (<c>DateOnly</c>, <c>DateTime</c>) or a time of day (<c>TimeOnly</c>), or nullable for a field that may stay
/// empty. It is the browser's own picker, so it speaks the browser's language and works on a phone.
/// </summary>
/// <typeparam name="T">The value's type.</typeparam>
public sealed partial class LynxDateField<T> : LynxInput<T>
{
    private static readonly bool IsTime = (Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T)) == typeof(TimeOnly);
    // HTML's own format, whatever the language of the page.
    private static readonly string Format = IsTime ? "HH:mm" : "yyyy-MM-dd";

    [Inject] private LynxTexts Texts { get; set; } = default!;

    private static string? Show(T? value) => (value as IFormattable)?.ToString(Format, CultureInfo.InvariantCulture);

    private Task ReadAsync(LynxDateEventArgs e)
    {
        if (!e.Half && string.IsNullOrEmpty(e.Value) && default(T) is null) return SetOrRedrawAsync(default);
        return !e.Half && BindConverter.TryConvertTo<T>(e.Value, CultureInfo.InvariantCulture, out var value)
            ? SetOrRedrawAsync(value)
            : RejectAsync(IsTime ? Texts.NotATime : Texts.NotADate);
    }
}
