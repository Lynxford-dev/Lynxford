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

    /// <summary>When an operation broke: no connection to the database, a bug. The details are in the log.</summary>
    public string Failed { get; set; } = "Something went wrong. Try again.";

    /// <summary>The button under a part of the page that did not load.</summary>
    public string TryAgain { get; set; } = "Try again";

    /// <summary>Someone else changed the record before this action.</summary>
    public string ChangedMeanwhile { get; set; } = "Someone else has just changed this. Look again and repeat if it is still needed.";

    /// <summary>In a place to drop files.</summary>
    public string DropFiles { get; set; } = "Drop a file here or choose one";

    /// <summary>Under it; {0} is the file's name.</summary>
    public string WrongFile { get; set; } = "{0}: files of this kind are not taken.";

    /// <summary>Under it; {0} is the file's name, {1} the limit in megabytes.</summary>
    public string FileTooBig { get; set; } = "{0} is larger than {1} MB.";

    /// <summary>Under it; {0} is the limit.</summary>
    public string TooManyFiles { get; set; } = "No more than {0} at once.";

    /// <summary>What a screen reader says on the pager.</summary>
    public string Pages { get; set; } = "Pages";

    /// <summary>In the pager: from {0} to {1} of {2}.</summary>
    public string Range { get; set; } = "{0}–{1} of {2}";

    /// <summary>What a screen reader says on the pager's arrow back.</summary>
    public string Previous { get; set; } = "Previous page";

    /// <summary>What a screen reader says on the pager's arrow forward.</summary>
    public string Next { get; set; } = "Next page";

    /// <summary>What a screen reader says on the tick of a row.</summary>
    public string Select { get; set; } = "Select";

    /// <summary>What a screen reader says on the tick over all rows.</summary>
    public string SelectAll { get; set; } = "Select all";

    /// <summary>Under a search field when the form is sent with a text that names no option.</summary>
    public string NotOnTheList { get; set; } = "Choose one from the list.";
}
