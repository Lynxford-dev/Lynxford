using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Lynxford.Blazor;

/// <summary>
/// A button that waits for its own work: while <see cref="OnClick"/> runs it shows that it is busy and takes no more clicks,
/// so a page needs no <c>saving</c> flag. While a dialog it has opened waits for the user, it does not look busy. It is not disabled meanwhile: the focus would jump away.
/// </summary>
public sealed partial class LynxButton : ComponentBase
{
    private bool running;
    private int openBefore;

    [Inject] private PageGuard Guard { get; set; } = default!;
    [Inject] private LynxDialogs Dialogs { get; set; } = default!;

    /// <summary>What the click does.</summary>
    [Parameter] public EventCallback<MouseEventArgs> OnClick { get; set; }

    /// <summary>How much the button stands out.</summary>
    [Parameter] public LynxButtonVariant Variant { get; set; }

    /// <summary>Busy with something started elsewhere.</summary>
    [Parameter] public bool Busy { get; set; }

    /// <summary>It is shown, but cannot be pressed.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>Small enough for a table row or a toolbar.</summary>
    [Parameter] public bool Dense { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>What the button says.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>HTML attributes: <c>title</c>, and <c>aria-label</c> when there is only an icon.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    // A dialog opened by this click waits for the user, not the user for the button.
    private bool Working => running && Dialogs.Open.Count <= openBefore;

    private string VariantClass => Variant switch
    {
        LynxButtonVariant.Primary => "lynx-button--primary",
        LynxButtonVariant.Danger => "lynx-button--danger",
        LynxButtonVariant.Quiet => "lynx-button--quiet",
        _ => "",
    };

    private async Task ClickAsync(MouseEventArgs e)
    {
        // Clicked before the browser learned that it cannot be pressed any more.
        if (Busy || running || Disabled) return;
        running = true;
        openBefore = Dialogs.Open.Count;
        Dialogs.OpenChanged += Refresh;
        try
        {
            await Guard.RunAsync(() => OnClick.InvokeAsync(e), nameof(OnClick));
        }
        finally
        {
            Dialogs.OpenChanged -= Refresh;
            running = false;
        }
    }

    private void Refresh() => _ = InvokeAsync(StateHasChanged);
}
