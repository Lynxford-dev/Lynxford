using Lynxford.Blazor;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Notifications.Blazor;

/// <summary>Everything the user was told, read or not: what "All notifications" in the bell opens.</summary>
public sealed partial class LynxNoticesDialog : ComponentBase
{
    [CascadingParameter] private LynxDialogHandle Dialog { get; set; } = default!;

    /// <summary>Only the notices of this <see cref="INotice.Scope"/> and those without one; all when not given.</summary>
    [Parameter] public string? Scope { get; set; }
}
