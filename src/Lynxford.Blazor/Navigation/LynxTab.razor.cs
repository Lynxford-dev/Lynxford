using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>One of the <see cref="LynxTabs"/>.</summary>
public sealed partial class LynxTab : ComponentBase, IDisposable
{
    private (string, bool, int?) shown;

    [CascadingParameter] private LynxTabs Tabs { get; set; } = default!;
    [CascadingParameter] private LynxForm? Form { get; set; }

    /// <summary>What the tab says.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>What the page calls it, in <c>@bind-Active</c> or in the address. The title when not given.</summary>
    [Parameter] public string? Name { get; set; }

    /// <summary>A number beside the title: how many are inside.</summary>
    [Parameter] public int? Count { get; set; }

    /// <summary>Cannot be opened now.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>The content.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    internal string Id { get; } = $"lynx-{Guid.NewGuid():N}";
    internal string Key => Name ?? Title;
    private bool Open => Tabs.Current == this;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        shown = (Title, Disabled, Count);
        Tabs.Changed += StateHasChanged;
        Tabs.Add(this);
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        // The titles are drawn before the tabs inside get their new parameters.
        if (shown == (Title, Disabled, Count)) return;
        shown = (Title, Disabled, Count);
        Tabs.Refresh();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Tabs.Changed -= StateHasChanged;
        Tabs.Remove(this);
    }
}
