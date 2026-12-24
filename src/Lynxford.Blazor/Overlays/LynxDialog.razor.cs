using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// What a dialog looks like: a title with a ✕, a body that scrolls, buttons that stay in sight. The markup of a component that
/// <see cref="LynxDialogs"/> opens; a <see cref="LynxForm"/> goes around it, so that the buttons are inside the form.
/// </summary>
public sealed partial class LynxDialog : ComponentBase
{
    private readonly string titleId = $"lynx-{Guid.NewGuid():N}";

    [CascadingParameter] private LynxDialogHandle Dialog { get; set; } = default!;

    /// <summary>The title.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>A line under the title: whose record it is.</summary>
    [Parameter] public string? Subtitle { get; set; }

    /// <summary>What stands before the title: an icon, the photo of the person it is about.</summary>
    [Parameter] public RenderFragment? Start { get; set; }

    /// <summary>What stands in the title bar before the ✕: the buttons of a viewer, whose body needs all the height.</summary>
    [Parameter] public RenderFragment? End { get; set; }

    /// <summary>A CSS width: <c>48rem</c>. The dialog is never wider than the window.</summary>
    [Parameter] public string? Width { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>The body.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>The buttons at the bottom, <see cref="LynxFormErrors"/> beside them.</summary>
    [Parameter] public RenderFragment? Actions { get; set; }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        if (Dialog is null)
            throw new InvalidOperationException($"{nameof(LynxDialog)} is shown by {nameof(LynxDialogs)}.{nameof(LynxDialogs.ShowAsync)}, not placed on a page.");
    }
}
