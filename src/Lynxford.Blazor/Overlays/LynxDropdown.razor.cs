using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>A button that opens a small panel with anything in it: a period with two dates, a price from and to.</summary>
public sealed partial class LynxDropdown : ComponentBase
{
    private readonly string ownId = $"lynx-{Guid.NewGuid():N}";
    private bool open;

    /// <summary>What stands in the button.</summary>
    [Parameter, EditorRequired] public RenderFragment? Trigger { get; set; }

    /// <summary>The small arrow after it. Off when the button is only an icon.</summary>
    [Parameter] public bool Arrow { get; set; } = true;

    /// <summary>What the panel holds.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>It is shown, but cannot be pressed.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>The HTML id of the button; one of its own when not given.</summary>
    [Parameter] public string? Id { get; set; }

    /// <summary>Small enough for a table row or a toolbar.</summary>
    [Parameter] public bool Dense { get; set; }

    /// <summary>CSS classes of the button.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes of the button.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    // The popup looks for the button by its id, so one given by the page is the one to look for.
    private string ButtonId => Id ?? ownId;
}
