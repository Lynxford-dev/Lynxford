using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>Reads a number the way people type it.</summary>
internal static class NumberText
{
    /// <summary>False when the text is not a <typeparamref name="T"/>; an empty text is null, or not a number when T cannot be null.</summary>
    public static bool TryRead<T>(string? text, out T? value)
    {
        value = default;
        var digits = string.Concat((text ?? "").Where(c => !char.IsWhiteSpace(c))).Replace(',', '.');
        if (digits.Length == 0) return default(T) is null;
        // Two separators ("1,234.56") would mean guessing which one is decimal.
        if (digits.Count(c => c == '.') > 1) return false;
        return BindConverter.TryConvertTo(digits, CultureInfo.InvariantCulture, out value);
    }
}
