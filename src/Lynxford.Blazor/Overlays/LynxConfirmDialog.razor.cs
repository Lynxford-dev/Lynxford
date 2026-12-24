using System.ComponentModel;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>The question <see cref="LynxDialogs.ConfirmAsync"/> asks.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed partial class LynxConfirmDialog : ComponentBase
{
    [CascadingParameter] private LynxDialogHandle Dialog { get; set; } = default!;

    /// <summary>The question.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>What will happen.</summary>
    [Parameter, EditorRequired] public string Text { get; set; } = "";

    /// <summary>What the button says.</summary>
    [Parameter, EditorRequired] public string Yes { get; set; } = "";

    /// <summary>The button is red and not the one Enter presses.</summary>
    [Parameter] public bool Danger { get; set; }
}
