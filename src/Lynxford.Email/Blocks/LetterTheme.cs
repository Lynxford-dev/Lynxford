namespace Lynxford.Email;

/// <summary>
/// The colours, the font and the width of every letter, set once: <c>o.Theme = new() { Accent = "#22523a" }</c>. CSS variables
/// would not do: mail programs do not know them, so the values are written into each block.
/// </summary>
public sealed record LetterTheme
{
    /// <summary>Buttons and links.</summary>
    public string Accent { get; init; } = "#1d5fa8";

    /// <summary>The text on a button.</summary>
    public string OnAccent { get; init; } = "#ffffff";

    /// <summary>The text.</summary>
    public string Text { get; init; } = "#1c2430";

    /// <summary>Notes, labels, the footer.</summary>
    public string Muted { get; init; } = "#5b6573";

    /// <summary>Around the letter, and under a code or a list of rows.</summary>
    public string Paper { get; init; } = "#f3f5f7";

    /// <summary>The letter itself.</summary>
    public string Surface { get; init; } = "#ffffff";

    /// <summary>Lines between things.</summary>
    public string Line { get; init; } = "#d9dee5";

    /// <summary>Fonts the recipient's computer has: a letter cannot bring its own.</summary>
    public string Font { get; init; } = "'Segoe UI',Roboto,Helvetica,Arial,sans-serif";

    /// <summary>The font of a code.</summary>
    public string CodeFont { get; init; } = "Consolas,Menlo,'Courier New',monospace";

    /// <summary>Rounded corners, in pixels. Outlook on Windows draws them square.</summary>
    public int Radius { get; init; } = 8;

    /// <summary>The width of the letter in pixels; a phone makes it narrower.</summary>
    public int Width { get; init; } = 560;
}
