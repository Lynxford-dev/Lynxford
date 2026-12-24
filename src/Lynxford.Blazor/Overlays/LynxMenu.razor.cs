using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Lynxford.Blazor;

/// <summary>
/// A button that opens a list of actions, each a <see cref="LynxMenuItem"/>; an <c>&lt;hr /&gt;</c> divides them. Without a
/// <see cref="Trigger"/> it is the three dots at the end of a row.
/// </summary>
public sealed partial class LynxMenu : ComponentBase
{
    private readonly string ownId = $"lynx-{Guid.NewGuid():N}";
    private bool open;

    [Inject] private PageGuard Guard { get; set; } = default!;

    /// <summary>What stands in the button.</summary>
    [Parameter] public RenderFragment? Trigger { get; set; }

    /// <summary>The items.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>A click on the button, beside the opening: <c>@onclick</c>.</summary>
    [Parameter] public EventCallback<MouseEventArgs> OnClick { get; set; }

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

    /// <inheritdoc />
    protected override void OnParametersSet() => open &= !Disabled;

    private async Task ToggleAsync(MouseEventArgs e)
    {
        open = !open && !Disabled;
        await Guard.RunAsync(() => OnClick.InvokeAsync(e), nameof(OnClick));
    }

    // The popup looks for the button by its id, so one given by the page is the one to look for.
    private string ButtonId => Id ?? ownId;

    internal void Close()
    {
        open = false;
        StateHasChanged();
    }
}
