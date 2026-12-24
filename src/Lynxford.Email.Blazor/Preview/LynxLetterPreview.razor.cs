using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Email.Blazor;

/// <summary>A letter exactly as it is sent: on a wide or a narrow screen, or its plain-text part.</summary>
public sealed partial class LynxLetterPreview : ComponentBase
{
    private const int GmailLimit = 102_000;

    private bool asText;
    private bool onPhone;

    /// <summary>The letter.</summary>
    [Parameter, EditorRequired] public RenderedLetter Letter { get; set; } = default!;

    /// <summary>Who it is for.</summary>
    [Parameter] public string? To { get; set; }

    // A link opens a new window, and the sandbox opens none: a click on a real reset link must not use it up.
    private string Page => Head().Replace(Letter.Html, "$0<base target=\"_blank\" />", 1);

    // A letter of the app's own markup may write it in its own way, or leave it out: then the start of the page.
    [GeneratedRegex(@"<head\b[^>]*>|^(?![\s\S]*<head\b)(\s*<!doctype[^>]*>)?(\s*<html\b[^>]*>)?", RegexOptions.IgnoreCase)]
    private static partial Regex Head();
}
