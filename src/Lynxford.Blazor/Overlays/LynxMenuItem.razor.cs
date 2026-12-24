using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Lynxford.Blazor;

/// <summary>One action of a <see cref="LynxMenu"/>, or a link. The menu closes first, then the action runs.</summary>
public sealed partial class LynxMenuItem : ComponentBase
{
    private bool clicked;

    [CascadingParameter] private LynxMenu Menu { get; set; } = default!;
    [Inject] private PageGuard Guard { get; set; } = default!;

    /// <summary>What it does.</summary>
    [Parameter] public EventCallback<MouseEventArgs> OnClick { get; set; }

    /// <summary>Where it leads.</summary>
    [Parameter] public string? Href { get; set; }

    /// <summary>Deletes, or cannot be undone.</summary>
    [Parameter] public bool Danger { get; set; }

    /// <summary>It is shown, but cannot be pressed.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>What it says.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    private async Task ClickAsync(MouseEventArgs e)
    {
        // The menu leaves the screen only when the browser hears of it: a second click may still come. Opened again, it has new items.
        if (clicked || Disabled) return;
        clicked = true;
        Menu.Close();
        await Guard.RunAsync(() => OnClick.InvokeAsync(e), nameof(OnClick));
    }
}
