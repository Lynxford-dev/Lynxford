using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>Reads a number the way people type it.</summary>
internal static partial class NumberText
{
    /// <summary>False when the text is not a <typeparamref name="T"/>; an empty text is null, or not a number when T cannot be null.</summary>
    public static bool TryRead<T>(string? text, out T? value)
    {
        value = default;
        var digits = Clean(text).Replace(',', '.');
        if (digits.Length == 0) return default(T) is null;
        // .NET would read "100-" as minus a hundred.
        if (digits[^1] == '-') return false;
        // Two separators ("1,234.56") would mean guessing which one is decimal.
        if (digits.Count(c => c == '.') > 1) return false;
        return BindConverter.TryConvertTo(digits, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>
    /// "1,234" where the comma stands between thousands, "1.234" where the dot does: a thousand to its reader, one and a bit to
    /// <see cref="TryRead"/>.
    /// </summary>
    public static bool IsUnclear(string? text, CultureInfo culture) =>
        Thousands().Match(Clean(text)) is { Success: true } match && match.Groups[1].Value == culture.NumberFormat.NumberGroupSeparator;

    // Some languages write a minus of their own (U+2212), some put an invisible mark of direction before it,
    // and Arabic and Persian have separators of their own: U+066B before the fraction, U+066C between thousands.
    private static string Clean(string? text) =>
        string.Concat((text ?? "").Where(c => !char.IsWhiteSpace(c) && char.GetUnicodeCategory(c) != UnicodeCategory.Format))
            .Replace('\u2212', '-').Replace('\u066b', '.').Replace("\u066c", "", StringComparison.Ordinal);

    [GeneratedRegex(@"^-?[1-9]\d{0,2}([.,])\d{3}$")]
    private static partial Regex Thousands();
}
