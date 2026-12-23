using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Lynxford.Blazor;

/// <summary>
/// Where dialogs, popups and toasts are drawn, over the page and outside of whatever scrolls or clips there. Put one
/// <c>&lt;LynxHost /&gt;</c> at the end of the layout, in its interactive part.
/// </summary>
public sealed partial class LynxHost : ComponentBase
{
    private string path = "";

    /// <summary>How many toasts are shown at a time; the rest wait their turn.</summary>
    [Parameter] public int MaxToasts { get; set; } = 5;

    /// <inheritdoc />
    protected override void OnParametersSet() => Toasts.Max = MaxToasts;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        path = PathOf(Navigation.Uri);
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

    // Another filter or tab in the address is the same page: the dialog and what is typed in it stay.
    private void Leave(object? sender, LocationChangedEventArgs e)
    {
        var to = PathOf(e.Location);
        if (to == path) return;
        path = to;
        Dialogs.CloseAll();
    }

    private static string PathOf(string address) => new Uri(address).GetLeftPart(UriPartial.Path);
}
