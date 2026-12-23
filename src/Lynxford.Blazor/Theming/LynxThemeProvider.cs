using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;

namespace Lynxford.Blazor;

/// <summary>
/// Gives the whole page a <see cref="LynxTheme"/>: <c>&lt;LynxThemeProvider Theme="theme" /&gt;</c>, once in the layout. Another theme
/// spreads over the page from the place of the click. An app with one theme can set the variables in its own stylesheet instead.
/// </summary>
public sealed class LynxThemeProvider : ComponentBase, IAsyncDisposable
{
    private ElementReference style;
    private IJSObjectReference? module;
    private LynxTheme? shown;

    [Inject] private IJSRuntime JS { get; set; } = default!;

    /// <summary>The theme.</summary>
    [Parameter, EditorRequired] public LynxTheme Theme { get; set; } = LynxTheme.Light;

    /// <inheritdoc />
    protected override void OnInitialized() => shown = Theme;

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.OpenElement(0, "style");
        builder.AddElementReferenceCapture(1, element => style = element);
        builder.AddContent(2, shown!.Css);
        builder.CloseElement();
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Loaded before the first change: it has to see the click that makes it.
        module ??= await JS.InvokeAsync<IJSObjectReference>("import", "./_content/Lynxford.Blazor/lynx-theme.js");
        if (shown == Theme) return;
        // The script puts the new colours on the page, and only then does Blazor learn of them: the other way round there
        // would be no moment with both to animate.
        shown = Theme;
        await module.InvokeVoidAsync("change", style, shown.Css);
        StateHasChanged();
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        try
        {
            if (module is not null) await module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The tab is gone, and the module with it.
        }
    }
}
