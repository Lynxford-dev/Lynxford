namespace Lynxford.Blazor;

/// <summary>What the components say to the user, set once in <see cref="LynxfordBlazorExtensions.AddLynxfordBlazor"/>.</summary>
public sealed class LynxTexts
{
    /// <summary>Stands before the names of the fields to correct.</summary>
    public string CheckFields { get; set; } = "Check:";

    /// <summary>Someone else saved the record while the user was editing it.</summary>
    public string Conflict { get; set; } = "Someone else has changed this record.";

    /// <summary>The button that replaces what the user typed with the saved record.</summary>
    public string TakeFresh { get; set; } = "Show their version";

    /// <summary>The button that keeps what the user typed; the next save replaces the other person's version.</summary>
    public string KeepMine { get; set; } = "Keep mine";
}
