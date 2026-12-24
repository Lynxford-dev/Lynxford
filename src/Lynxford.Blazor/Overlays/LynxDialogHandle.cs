using System.Diagnostics.CodeAnalysis;

namespace Lynxford.Blazor;

/// <summary>
/// An open dialog, as its own component sees it: <c>[CascadingParameter] LynxDialogHandle Dialog { get; set; }</c>.
/// </summary>
public sealed class LynxDialogHandle
{
    private readonly LynxDialogs dialogs;
    private readonly TaskCompletionSource<DialogOutcome> closed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal LynxDialogHandle(LynxDialogs dialogs, Type component, Dictionary<string, object?> parameters)
    {
        this.dialogs = dialogs;
        Component = component;
        Parameters = parameters;
    }

    internal Type Component { get; }
    internal Dictionary<string, object?> Parameters { get; }
    [SuppressMessage("Usage", "VSTHRD003", Justification = "The task ends when the user closes the dialog; nothing is blocked meanwhile.")]
    internal Task<DialogOutcome> Closed => closed.Task;

    /// <summary>The page it was opened on; set by <see cref="LynxHost"/>.</summary>
    internal string? Path { get; set; }

    /// <summary>The <see cref="LynxForm"/> inside is saving: closing now would hide how it ended.</summary>
    internal bool Saving { get; set; }

    /// <summary>
    /// Something was saved while the dialog stays open, so whoever opened it has to reload, however it is closed later.
    /// </summary>
    public bool Saved { get; set; }

    /// <summary>Closes the dialog: it did its work. The opener gets <paramref name="value"/> if it asked for one.</summary>
    public void Done(object? value = null) => End(new(true, value));

    /// <summary>Closes the dialog: the user gave up. Escape, the ✕ and a click beside the dialog do the same.</summary>
    public void Cancel()
    {
        if (!Saving) End();
    }

    internal void End() => End(new(Saved, null));

    private void End(DialogOutcome outcome)
    {
        if (closed.TrySetResult(outcome)) dialogs.Remove(this);
    }
}
