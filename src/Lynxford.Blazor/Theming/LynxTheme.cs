using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Lynxford.Blazor;

/// <summary>
/// The colours of all the components, shown by <see cref="LynxThemeProvider"/>. Take a ready one and change what differs:
/// <c>LynxTheme.Light with { Accent = "#22523a", Radius = 0 }</c>. A colour is <c>#rgb</c> or <c>#rrggbb</c> and nothing else, so
/// one the user has chosen and the database has kept cannot bring its own CSS along.
/// </summary>
public sealed partial record LynxTheme
{
    /// <summary>The theme of <c>lynx.css</c> itself.</summary>
    public static LynxTheme Light { get; } = new();

    /// <summary>Light text on a dark page.</summary>
    public static LynxTheme Dark { get; } = new()
    {
        IsDark = true,
        Accent = "#6fb1ff",
        Danger = "#ff8a80",
        Warning = "#f0b45b",
        Success = "#74cf95",
        Text = "#e8edf3",
        Muted = "#9aa6b4",
        Paper = "#11161d",
        Surface = "#1a212b",
        Hover = "#252e3a",
        Line = "#303a47",
        Border = "#6b7787",
    };

    /// <summary>The browser draws its own parts (scroll bars, the time picker) dark too.</summary>
    public bool IsDark { get; init; }

    /// <summary>What is chosen, and the main button. The text on it is black or white, whichever reads better.</summary>
    public string Accent { get; init => field = Color(value); } = "#1d5fa8";

    /// <summary>Errors, and what cannot be undone.</summary>
    public string Danger { get; init => field = Color(value); } = "#b3261e";

    /// <summary>What needs attention.</summary>
    public string Warning { get; init => field = Color(value); } = "#8a5300";

    /// <summary>It worked.</summary>
    public string Success { get; init => field = Color(value); } = "#1e6b3a";

    /// <summary>The text.</summary>
    public string Text { get; init => field = Color(value); } = "#1c2430";

    /// <summary>The less important text.</summary>
    public string Muted { get; init => field = Color(value); } = "#5b6573";

    /// <summary>The page. The components do not paint it; the app does, with <c>var(--lynx-paper)</c>.</summary>
    public string Paper { get; init => field = Color(value); } = "#f3f5f7";

    /// <summary>What lies on the page: fields, dialogs, tables.</summary>
    public string Surface { get; init => field = Color(value); } = "#ffffff";

    /// <summary>What the mouse stands on.</summary>
    public string Hover { get; init => field = Color(value); } = "#eef2f6";

    /// <summary>Lines between things.</summary>
    public string Line { get; init => field = Color(value); } = "#d9dee5";

    /// <summary>The border of fields and buttons.</summary>
    public string Border { get; init => field = Color(value); } = "#87909c";

    /// <summary>How round the corners are, in pixels.</summary>
    public int Radius { get; init; } = 8;

    /// <summary>Whether a text is a colour a theme takes; for the validator of a theme the user makes.</summary>
    public static bool IsColor(string? text) => text is not null && Hex().IsMatch(text);

    internal string Css
    {
        get
        {
            var css = new StringBuilder(":root{");
            foreach (var (name, value) in Variables) css.Append(CultureInfo.InvariantCulture, $"--lynx-{name}:{value};");
            return css.Append(IsDark ? "color-scheme:dark}" : "color-scheme:light}").ToString();
        }
    }

    internal IEnumerable<(string Name, string Value)> Variables =>
    [
        ("accent", Accent), ("on-accent", On(Accent)), ("danger", Danger), ("on-danger", On(Danger)), ("warning", Warning), ("success", Success),
        ("text", Text), ("muted", Muted), ("paper", Paper), ("surface", Surface), ("hover", Hover), ("line", Line), ("border", Border),
        ("radius", $"{Radius}px"),
    ];

    /// <summary>Black or white: the one with more contrast on this colour (WCAG 2, relative luminance).</summary>
    private static string On(string color)
    {
        var hex = color.Length == 4 ? string.Concat(color[1..].Select(c => $"{c}{c}")) : color[1..];
        var light = 0.2126 * Part(0) + 0.7152 * Part(2) + 0.0722 * Part(4);
        return 1.05 / (light + 0.05) >= (light + 0.05) / 0.05 ? "#ffffff" : "#000000";

        double Part(int at)
        {
            var part = int.Parse(hex.AsSpan(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255d;
            return part <= 0.04045 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4);
        }
    }

    private static string Color(string value, [CallerMemberName] string name = "") =>
        IsColor(value) ? value : throw new ArgumentException($"{name} is a colour like #1d5fa8, not \"{value}\".", name);

    [GeneratedRegex(@"\A#([0-9a-fA-F]{3}|[0-9a-fA-F]{6})\z")]
    private static partial Regex Hex();
}
