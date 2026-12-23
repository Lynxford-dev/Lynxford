using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>Yes or no: a tick, or a switch for a setting that takes effect at once.</summary>
public sealed partial class LynxCheckbox : LynxInput<bool>
{
    /// <summary>Drawn as a switch.</summary>
    [Parameter] public bool Switch { get; set; }
}
