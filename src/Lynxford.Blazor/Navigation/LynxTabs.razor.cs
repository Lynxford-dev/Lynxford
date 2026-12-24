using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// Parts of a page of which one is seen: <see cref="LynxTab"/>s. Inside a <see cref="LynxForm"/> the closed ones are kept, with what
/// was typed there, and the form opens the one with a field to correct. Elsewhere a closed tab does not exist, so it loads
/// nothing until it is opened.
/// </summary>
public sealed partial class LynxTabs : ComponentBase
{
    private readonly List<LynxTab> tabs = [];
    // The tab itself, so that a new title ("Files (4)") does not close it; the name when only the page has spoken.
    private LynxTab? opened;
    private string? chosen;
    private string? given;

    [Inject] private PageGuard Guard { get; set; } = default!;

    /// <summary>The name of the open tab: <c>@bind-Active</c>. Not needed when the page does not care.</summary>
    [Parameter] public string? Active { get; set; }

    /// <summary>Set by <c>@bind-Active</c>.</summary>
    [Parameter] public EventCallback<string?> ActiveChanged { get; set; }

    /// <summary>CSS classes of the row of titles.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes of the row of titles, such as <c>aria-label</c>.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    /// <summary>The <see cref="LynxTab"/>s.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    // A name that is not there (an old link) opens the first tab.
    internal LynxTab? Current => opened is { Disabled: false } ? opened : tabs.Find(t => t.Key == chosen && !t.Disabled) ?? tabs.Find(t => !t.Disabled);

    internal event Action? Changed;

    // ponytail: a tab that appears later goes last; give it Disabled instead of an @if when its place matters.
    internal void Add(LynxTab tab)
    {
        tabs.Add(tab);
        Refresh();
    }

    internal void Remove(LynxTab tab)
    {
        tabs.Remove(tab);
        if (opened == tab) opened = null;
        Refresh();
    }

    internal void Refresh()
    {
        StateHasChanged();
        Changed?.Invoke();
    }

    internal Task OpenAsync(LynxTab tab)
    {
        opened = tab;
        chosen = tab.Key;
        Refresh();
        return Guard.RunAsync(() => ActiveChanged.InvokeAsync(chosen), nameof(ActiveChanged));
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        // Only what the page has changed: the rest is where the user left it, bound or not.
        if (Active == given) return;
        given = Active;
        if (Active is null || Active == chosen) return;
        opened = null;
        chosen = Active;
        Changed?.Invoke();
    }
}
