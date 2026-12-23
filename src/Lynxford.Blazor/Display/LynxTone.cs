namespace Lynxford.Blazor;

/// <summary>What a message is about.</summary>
public enum LynxTone
{
    /// <summary>Good to know.</summary>
    Info = 0,

    /// <summary>It worked.</summary>
    Success,

    /// <summary>It worked, but something needs attention.</summary>
    Warning,

    /// <summary>It did not work.</summary>
    Danger,
}
