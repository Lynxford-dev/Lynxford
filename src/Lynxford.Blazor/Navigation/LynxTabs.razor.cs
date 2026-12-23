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
    private string? chosen;
    private string? given;

    /// <summary>The name of the open tab: <c>@bind-Active</c>. Not needed when the page does not care.</summary>
    [Parameter] public string? Active { get; set; }

    /// <summary>Set by <c>@bind-Active</c>.</summary>
    [Parameter] public EventCallback<string?> ActiveChanged { get; set; }

    /// <summary>CSS classes of the row of titles.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>The <see cref="LynxTab"/>s.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    // A name that is not there (an old link) opens the first tab.
    internal LynxTab? Current => tabs.Find(t => t.Key == chosen && !t.Disabled) ?? tabs.Find(t => !t.Disabled);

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
        Refresh();
    }

    internal void Refresh()
    {
        StateHasChanged();
        Changed?.Invoke();
    }

    internal Task OpenAsync(LynxTab tab)
    {
        chosen = tab.Key;
        Refresh();
        return ActiveChanged.InvokeAsync(chosen);
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        // Only what the page has changed: the rest is where the user left it, bound or not.
        if (Active == given) return;
        given = Active;
        if (Active is null || Active == chosen) return;
        chosen = Active;
        Changed?.Invoke();
    }
}
