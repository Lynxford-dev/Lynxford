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
    private string Page => Letter.Html.Replace("<head>", "<head><base target=\"_blank\" />", StringComparison.Ordinal);
}
