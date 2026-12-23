using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Lynxford.Blazor;

/// <summary>
/// Where dialogs, popups and toasts are drawn, over the page and outside of whatever scrolls or clips there. Put one
/// <c>&lt;LynxHost /&gt;</c> at the end of the layout, in its interactive part.
/// </summary>
public sealed partial class LynxHost : ComponentBase
{
    /// <summary>How many toasts are shown at a time; the rest wait their turn.</summary>
    [Parameter] public int MaxToasts { get; set; } = 5;

    /// <inheritdoc />
    protected override void OnParametersSet() => Toasts.Max = MaxToasts;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        Dialogs.Changed += Refresh;
        Popups.Changed += Refresh;
        Toasts.Changed += Refresh;
        Navigation.LocationChanged += Leave;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dialogs.Changed -= Refresh;
        Popups.Changed -= Refresh;
        Toasts.Changed -= Refresh;
        Navigation.LocationChanged -= Leave;
    }

    // A toast disappears by a timer, outside of Blazor's own thread of events.
    private void Refresh() => _ = InvokeAsync(StateHasChanged);

    private void Leave(object? sender, LocationChangedEventArgs e) => Dialogs.CloseAll();
}
