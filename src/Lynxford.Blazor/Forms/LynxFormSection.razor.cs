using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// A part of a <see cref="LynxForm"/> that is not always on screen: a tab, a folded block, a step. When the field to
/// correct is inside, the form opens it.
/// </summary>
public sealed partial class LynxFormSection : ComponentBase
{
    /// <summary>Whether the part is open.</summary>
    [Parameter, EditorRequired] public bool Visible { get; set; }

    /// <summary>Open the part, so that <see cref="Visible"/> becomes true: <c>OnReveal="() => tab = Tab.Contacts"</c>.</summary>
    [Parameter, EditorRequired] public EventCallback OnReveal { get; set; }

    /// <summary>The fields.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
