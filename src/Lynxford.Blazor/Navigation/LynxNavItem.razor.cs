using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Lynxford.Blazor;

/// <summary>One link of a <see cref="LynxNav"/>, marked while its page is open.</summary>
public sealed partial class LynxNavItem : ComponentBase
{
    /// <summary>What it says.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>Where it leads.</summary>
    [Parameter, EditorRequired] public string Href { get; set; } = "";

    /// <summary>An icon as in <see cref="LynxIcon"/>. A folded menu shows only it.</summary>
    [Parameter] public string? Icon { get; set; }

    /// <summary>How many wait there. Nothing is shown for zero.</summary>
    [Parameter] public int Count { get; set; }

    /// <summary>What the number means, under the pointer.</summary>
    [Parameter] public string? CountHint { get; set; }

    /// <summary>Under the pointer instead of the title: why it cannot be opened, for example.</summary>
    [Parameter] public string? Hint { get; set; }

    /// <summary>It is shown, but leads nowhere now.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>When it is marked. The pages below its address count too, except for the start page.</summary>
    [Parameter] public NavLinkMatch? Match { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    // Every address begins with that of the start page.
    private NavLinkMatch Matching => Match ?? (Href is "" or "/" ? NavLinkMatch.All : NavLinkMatch.Prefix);
}
