using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// The menu of a site: <see cref="LynxNavItem"/>s on the left or along the top. Inside an element with the class <c>lynx-shell</c>, next to
/// the page, it also gives the page its place. On the left the user can fold it to its icons, and the browser remembers that.
/// </summary>
public sealed partial class LynxNav : ComponentBase
{
    private LynxNavSide? stood;
    private bool moved;

    [Inject] private LynxTexts Texts { get; set; } = default!;

    /// <summary>Where it stands. It may change while the page is open.</summary>
    [Parameter] public LynxNavSide Side { get; set; }

    /// <summary>Whether the user can fold it on the left. Off when items have no icons.</summary>
    [Parameter] public bool Folds { get; set; } = true;

    /// <summary>Before the items: a logo. What must not be seen in a folded menu gets the class <c>lynx-nav__wide</c>.</summary>
    [Parameter] public RenderFragment? Start { get; set; }

    /// <summary>The <see cref="LynxNavItem"/>s.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>At the far end: settings, the user. Items stand here too.</summary>
    [Parameter] public RenderFragment? End { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes, such as <c>aria-label</c> when a page has two menus.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        moved |= stood is not null && stood != Side;
        stood = Side;
    }

    private bool CanFold => Folds && Side == LynxNavSide.Left;
}
