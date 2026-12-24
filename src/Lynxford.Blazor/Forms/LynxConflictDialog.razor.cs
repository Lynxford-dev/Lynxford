using System.ComponentModel;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>What <see cref="LynxForm"/> asks when someone else has saved the record first.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed partial class LynxConflictDialog : ComponentBase
{
    [CascadingParameter] private LynxDialogHandle Dialog { get; set; } = default!;
}
