using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>One action of a <see cref="LynxMenu"/>, or a link. The menu closes first, then the action runs.</summary>
public sealed partial class LynxMenuItem : ComponentBase
{
    [CascadingParameter] private LynxMenu Menu { get; set; } = default!;
    [Inject] private PageGuard Guard { get; set; } = default!;

    /// <summary>What it does.</summary>
    [Parameter] public EventCallback OnClick { get; set; }

    /// <summary>Where it leads, instead of <see cref="OnClick"/>.</summary>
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

    private async Task ClickAsync()
    {
        Menu.Close();
        await Guard.RunAsync(OnClick.InvokeAsync, nameof(OnClick));
    }
}
