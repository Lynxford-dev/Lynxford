using System.ComponentModel;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>What stands in the place of data that did not come. For <see cref="LynxLoad{T}"/> and <see cref="LynxTable{T}"/>.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed partial class LynxLoadFailure : ComponentBase
{
    /// <summary>Why.</summary>
    [Parameter, EditorRequired] public string Text { get; set; } = "";

    /// <summary>Asks again.</summary>
    [Parameter, EditorRequired] public EventCallback OnRetry { get; set; }
}
