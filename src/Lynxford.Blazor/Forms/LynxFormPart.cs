using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>A component that lives inside a <see cref="LynxForm"/> and cannot do without it: it renders again when the form's errors or state change.</summary>
public abstract class LynxFormPart : ComponentBase, IDisposable
{
    [CascadingParameter] internal LynxForm Form { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        if (Form is null)
            throw new InvalidOperationException($"{GetType().Name} works only inside a {nameof(LynxForm)}.");
        Form.Changed += StateHasChanged;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Leaves the form.</summary>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing && Form is not null)
            Form.Changed -= StateHasChanged;
    }
}
