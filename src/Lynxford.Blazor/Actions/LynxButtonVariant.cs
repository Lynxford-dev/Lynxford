namespace Lynxford.Blazor;

/// <summary>How much a <see cref="LynxButton"/> stands out.</summary>
public enum LynxButtonVariant
{
    /// <summary>An ordinary action.</summary>
    Normal = 0,

    /// <summary>The main action of the page or the dialog; there is one.</summary>
    Primary,

    /// <summary>Deletes, or cannot be undone.</summary>
    Danger,

    /// <summary>No border until pointed at: an icon in a row, a link among text.</summary>
    Quiet,
}
