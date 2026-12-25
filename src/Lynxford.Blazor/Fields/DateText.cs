using System.Globalization;
using System.Text;

namespace Lynxford.Blazor;

/// <summary>A date as people type it, in the order and with the separator of the page's language.</summary>
internal static class DateText
{
    /// <summary>The language's short date with whole parts: <c>dd.MM.yyyy</c>, <c>MM/dd/yyyy</c>. The script fills it in as the user types.</summary>
    public static string Pattern(CultureInfo culture)
    {
        var format = culture.DateTimeFormat;
        // Arabic puts an invisible mark of direction before it.
        var separator = format.DateSeparator.FirstOrDefault(c => !char.IsWhiteSpace(c) && char.GetUnicodeCategory(c) != UnicodeCategory.Format) is var s and not '\0' ? s : '.';
        var order = string.Concat(format.ShortDatePattern.Where(c => c is 'd' or 'M' or 'y').Distinct());
        return string.Join(separator, order.Select(c => c switch { 'd' => "dd", 'M' => "MM", _ => "yyyy" }));
    }

    /// <summary>The language's names for the calendar the days here are counted by; some languages have another one by default.</summary>
    public static DateTimeFormatInfo Gregorian(CultureInfo culture)
    {
        var format = culture.DateTimeFormat;
        if (format.Calendar is GregorianCalendar) return format;
        if (culture.OptionalCalendars.OfType<GregorianCalendar>().FirstOrDefault() is not { } calendar) return CultureInfo.InvariantCulture.DateTimeFormat;
        format = (DateTimeFormatInfo)format.Clone();
        format.Calendar = calendar;
        return format;
    }

    public static string Show(DateOnly day, CultureInfo culture) => day.ToString(Pattern(culture).Replace("/", "'/'", StringComparison.Ordinal), CultureInfo.InvariantCulture);

    /// <summary>Where the year is plain from the page: <c>23.02</c>, <c>02/23</c>.</summary>
    public static string ShowShort(DateOnly day, CultureInfo culture)
    {
        var pattern = Pattern(culture);
        return day.ToString(pattern.Replace("yyyy", "", StringComparison.Ordinal).Trim(pattern.First(c => !char.IsLetter(c)))
            .Replace("/", "'/'", StringComparison.Ordinal), CultureInfo.InvariantCulture);
    }

    /// <summary>Reads 23.02.2026, 23.2.26, 23 2 2026, 23022026, and 2026-02-23 pasted from elsewhere.</summary>
    public static bool TryRead(string text, CultureInfo culture, out DateOnly day)
    {
        day = default;
        var order = string.Concat(Pattern(culture).Where(char.IsLetter).Distinct());
        var parts = Parts(text);
        if (parts is [{ Length: 8 } whole]) parts = Cut(whole, order);
        if (parts.Count != 3) return false;
        if (parts[0].Length == 4) order = "yMd";

        var year = parts[order.IndexOf('y', StringComparison.Ordinal)];
        if (year.Length is not (2 or 4)) return false;
        var number = int.Parse(year, CultureInfo.InvariantCulture);
        if (year.Length == 2) number = CultureInfo.InvariantCulture.Calendar.ToFourDigitYear(number);
        return DateOnly.TryParseExact(
            $"{number:0000}-{Two('M')}-{Two('d')}", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);

        string Two(char part) => parts[order.IndexOf(part, StringComparison.Ordinal)].PadLeft(2, '0');
    }

    private static List<string> Parts(string text)
    {
        var parts = new List<string>();
        var part = new StringBuilder();
        foreach (var c in text + " ")
        {
            if (char.IsAsciiDigit(c)) part.Append(c);
            else if (part.Length > 0)
            {
                parts.Add(part.ToString());
                part.Clear();
            }
        }
        return parts;
    }

    private static List<string> Cut(string digits, string order)
    {
        var at = 0;
        return [.. order.Select(part =>
        {
            var length = part == 'y' ? 4 : 2;
            at += length;
            return digits.Substring(at - length, length);
        })];
    }
}
