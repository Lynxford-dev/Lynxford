namespace Lynxford.Blazor;

/// <summary>What a <see cref="LynxPopup"/> holds.</summary>
public enum LynxPopupKind
{
    /// <summary>Anything: a few fields, checkboxes. The focus goes inside, Tab stays inside.</summary>
    Panel = 0,

    /// <summary>Commands. The focus goes to the first one, the arrows move it.</summary>
    Menu,

    /// <summary>Options for the input it opens at. The focus stays in the input, the arrows mark an option, Enter picks it.</summary>
    List,
}
