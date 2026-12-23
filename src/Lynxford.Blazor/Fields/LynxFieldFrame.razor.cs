using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// The label above a field and the line with its hint or error below, the same for every field. An app's own field uses it
/// too: <c>&lt;LynxFieldFrame Field="this"&gt;&lt;input @attributes="Control" … /&gt;&lt;/LynxFieldFrame&gt;</c>.
/// </summary>
public sealed partial class LynxFieldFrame : ComponentBase
{
    /// <summary>The field this frame is around: <c>this</c>.</summary>
    [Parameter, EditorRequired] public LynxField Field { get; set; } = default!;

    /// <summary>The field is several inputs (radio buttons, chips), so the label names the group, not one input.</summary>
    [Parameter] public bool Group { get; set; }

    /// <summary>The field shows its label itself, as a checkbox does.</summary>
    [Parameter] public bool LabelInside { get; set; }

    /// <summary>The input.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
