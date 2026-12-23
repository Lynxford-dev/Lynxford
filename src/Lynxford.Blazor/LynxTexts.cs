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

    /// <summary>Under a number field, when what was typed is not a number.</summary>
    public string NotANumber { get; set; } = "Enter a number.";

    /// <summary>Under a date field, when only a part of the date is filled in or there is no such day.</summary>
    public string NotADate { get; set; } = "Enter a whole date.";

    /// <summary>Under a time field, when only a part of the time is filled in.</summary>
    public string NotATime { get; set; } = "Enter hours and minutes.";

    /// <summary>What a screen reader says on a ✕.</summary>
    public string Close { get; set; } = "Close";

    /// <summary>The button of a question that does nothing.</summary>
    public string Cancel { get; set; } = "Cancel";

    /// <summary>What a screen reader says on the three dots of a menu.</summary>
    public string Menu { get; set; } = "Actions";

    /// <summary>Takes all the ticks of a filter off.</summary>
    public string Clear { get; set; } = "Clear";

    /// <summary>In the list of a search field.</summary>
    public string NothingFound { get; set; } = "Nothing found";

    /// <summary>After a dialog broke and was closed.</summary>
    public string DialogBroke { get; set; } = "The window was closed because of an error. Try again.";
}
