using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>A person or a company: the photo, or the initials on a colour that is always the same for the same name.</summary>
public sealed partial class LynxAvatar : ComponentBase
{
    /// <summary>Whose it is; the initials and the colour come from it.</summary>
    [Parameter, EditorRequired] public string? Name { get; set; }

    /// <summary>The address of the photo or the logo. The initials when not given.</summary>
    [Parameter] public string? Image { get; set; }

    /// <summary>The width and the height, in pixels at the usual text size.</summary>
    [Parameter] public int Size { get; set; } = 32;

    /// <summary>
    /// What a hint and a screen reader say, for an avatar that stands alone. Without it a screen reader skips the avatar: the name
    /// is written beside it.
    /// </summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>CSS of its own: <c>style="margin:0"</c>.</summary>
    [Parameter] public string? Style { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    private string Look => string.Create(CultureInfo.InvariantCulture, $"--lynx-avatar:{Size / 16.0}rem;--lynx-hue:{Hue};{Style}");

    private string Initials => string.Concat((Name ?? "")
        .Split(' ')
        .Select(word => word.FirstOrDefault(char.IsLetterOrDigit))
        .Where(letter => letter != default)
        .Take(2)
        .Select(char.ToUpperInvariant));

    // Not GetHashCode: it differs after every start of the app, and so would the colours.
    private int Hue => (Name ?? "").Aggregate(0, (hue, letter) => (hue * 31 + letter) % 360);
}
