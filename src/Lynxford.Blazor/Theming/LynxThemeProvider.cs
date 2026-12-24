using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Lynxford.Blazor;

/// <summary>
/// Gives the whole page a <see cref="LynxTheme"/>: <c>&lt;LynxThemeProvider Theme="theme" /&gt;</c>, once in the layout. Another theme
/// spreads over the page from the place of the click. An app with one theme can set the variables in its own stylesheet instead.
/// </summary>
public sealed partial class LynxThemeProvider : ComponentBase, IAsyncDisposable
{
    private ElementReference style;
    private IJSObjectReference? module;
    private LynxTheme? shown;

    [Inject] private IJSRuntime JS { get; set; } = default!;

    [Inject] private ILogger<LynxThemeProvider> Logger { get; set; } = default!;

    /// <summary>For a Content-Security-Policy that allows only styles with a nonce.</summary>
    [Parameter] public string? Nonce { get; set; }

    /// <summary>The theme.</summary>
    [Parameter, EditorRequired] public LynxTheme Theme { get; set; } = LynxTheme.Light;

    /// <inheritdoc />
    protected override void OnInitialized() => shown = Theme;

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.OpenElement(0, "style");
        builder.AddAttribute(1, "nonce", Nonce);
        builder.AddElementReferenceCapture(2, element => style = element);
        builder.AddContent(3, shown!.Css);
        builder.CloseElement();
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        try
        {
            // Loaded before the first change: it has to see the click that makes it.
            module ??= await JS.InvokeAsync<IJSObjectReference>("import", "./_content/Lynxford.Blazor/lynx-theme.js");
            if (shown == Theme) return;
            // The script puts the new colours on the page, and only then does Blazor learn of them: the other way round there
            // would be no moment with both to animate.
            shown = Theme;
            await module.InvokeVoidAsync("change", style, shown.Css);
        }
        catch (JSException ex)
        {
            // Only the show is lost, the colours change all the same.
            LogNoScript(Logger, ex);
            if (shown == Theme && !firstRender) return;
            shown = Theme;
        }
        StateHasChanged();
    }

    [LoggerMessage(LogLevel.Warning, "lynx-theme.js could not be used; the theme changes without the animation.")]
    private static partial void LogNoScript(ILogger logger, Exception exception);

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
