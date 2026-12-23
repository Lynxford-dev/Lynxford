using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Email;

/// <summary>
/// The page of a letter: a card on a quiet background, with a header and a footer around it. An app wraps it once in a
/// component of its own with its logo and address, and every letter uses that.
/// </summary>
public sealed partial class LetterLayout : ComponentBase
{
    private static readonly string Tail = string.Concat(Enumerable.Repeat("&#8199;&#847; ", 60));

    [CascadingParameter] private LetterTheme Theme { get; set; } = default!;

    /// <summary>The heading in the letter. The subject is <see cref="ILetter.Subject"/>.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>What the list of letters shows after the subject. It is not seen in the letter.</summary>
    [Parameter] public string? Preheader { get; set; }

    /// <summary>The language, for screen readers and offers to translate; the one of the current culture by default.</summary>
    [Parameter] public string Language { get; set; } = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    /// <summary>Above the card: a logo.</summary>
    [Parameter] public RenderFragment? Header { get; set; }

    /// <summary>The blocks.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Under the card: who sent it and why.</summary>
    [Parameter] public RenderFragment? Footer { get; set; }
}
