namespace Lynxford.Blazor;

/// <summary>What the browser says about a date input once the user has stopped changing it.</summary>
public sealed class LynxDateEventArgs : EventArgs
{
    /// <summary>The date or time in HTML's format; empty when there is none.</summary>
    public string? Value { get; set; }

    /// <summary>Only a part is filled in, or there is no such day (31 February): the browser then gives no value.</summary>
    public bool Half { get; set; }
}
