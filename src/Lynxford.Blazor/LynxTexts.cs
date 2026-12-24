using System.Globalization;

namespace Lynxford.Blazor;

/// <summary>What the components say to the user, set once in <see cref="LynxfordBlazorExtensions.AddLynxfordBlazor"/>.</summary>
public sealed class LynxTexts
{
    /// <summary>
    /// The language of dates and numbers in the components. The thread's when not given; an app that keeps its threads on the invariant
    /// culture names it here: <c>t.Culture = CultureInfo.GetCultureInfo("uk-UA")</c>.
    /// </summary>
    public CultureInfo Culture { get => field ?? CultureInfo.CurrentCulture; set; }

    /// <summary>
    /// Where the users are, for "today" in a calendar and a scheduler: at one in the morning in Kyiv a server on UTC still has
    /// yesterday. The server's own when not given.
    /// </summary>
    public TimeZoneInfo? TimeZone { get; set; }

    /// <summary>Stands before the names of the fields to correct.</summary>
    public string CheckFields { get; set; } = "Check:";

    /// <summary>Someone else saved the record while the user was editing it.</summary>
    public string Conflict { get; set; } = "Someone else has changed this record";

    /// <summary>What it means, under the title of the dialog after a conflict.</summary>
    public string ConflictHelp { get; set; } = "It happened while you were editing. Your version is not saved.";

    /// <summary>The question above the two answers.</summary>
    public string ConflictQuestion { get; set; } = "Which version should stay?";

    /// <summary>Replaces what the user typed with the saved record.</summary>
    public string TakeFresh { get; set; } = "Take their version";

    /// <summary>What becomes of the user's own changes then.</summary>
    public string TakeFreshHelp { get; set; } = "The form will show what they saved. What you typed is lost.";

    /// <summary>Saves what the user typed over the other person's version.</summary>
    public string KeepMine { get; set; } = "Save mine";

    /// <summary>What becomes of the other person's changes then.</summary>
    public string KeepMineHelp { get; set; } = "Yours is saved at once and replaces what they saved.";

    /// <summary>Closes that dialog without a decision.</summary>
    public string BackToForm { get; set; } = "Back to the form";

    /// <summary>In the form, while the user has not decided yet.</summary>
    public string NotSaved { get; set; } = "Not saved: someone else has changed this record. Save again to choose whose version stays.";

    /// <summary>Under a number field, when what was typed is not a number.</summary>
    public string NotANumber { get; set; } = "Enter a number.";

    /// <summary>Under a number field, when a comma or a dot may stand between thousands or before a fraction: "1,234".</summary>
    public string UnclearNumber { get; set; } = "Write thousands without a comma or a dot.";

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

    /// <summary>In the list of a search field that has nothing to offer until something is typed.</summary>
    public string TypeToSearch { get; set; } = "Start typing to search";

    /// <summary>After a dialog broke and was closed.</summary>
    public string DialogBroke { get; set; } = "The window was closed because of an error. Try again.";

    /// <summary>When an operation broke: no connection to the database, a bug. The details are in the log.</summary>
    public string Failed { get; set; } = "Something went wrong. Try again.";

    /// <summary>A form was saved, and what the page did after that broke.</summary>
    public string SavedButBroken { get; set; } = "It is saved, but the page could not go on. Reload it.";

    /// <summary>The button under a part of the page that did not load.</summary>
    public string TryAgain { get; set; } = "Try again";

    /// <summary>Someone else changed the record before this action.</summary>
    public string ChangedMeanwhile { get; set; } = "Someone else has just changed this. Look again and repeat if it is still needed.";

    /// <summary>Under a loader.</summary>
    public string Loading { get; set; } = "Loading…";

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

    /// <summary>Under a date field, when the day is too early, too late or a day off.</summary>
    public string DayIsOff { get; set; } = "This day cannot be chosen.";

    /// <summary>One letter each for day, month and year, shown in an empty date field: <c>дмг</c>.</summary>
    public string DayMonthYear { get; set; } = "dmy";

    /// <summary>What a screen reader says on the button of a date field.</summary>
    public string OpenCalendar { get; set; } = "Open the calendar";

    /// <summary>The calendar's button for today.</summary>
    public string Today { get; set; } = "Today";

    /// <summary>What a screen reader says on the calendar's arrow back.</summary>
    public string PreviousMonth { get; set; } = "Previous month";

    /// <summary>What a screen reader says on the calendar's arrow forward.</summary>
    public string NextMonth { get; set; } = "Next month";

    /// <summary>The same, when the calendar shows a year.</summary>
    public string PreviousYear { get; set; } = "Previous year";

    /// <summary>The same, when the calendar shows a year.</summary>
    public string NextYear { get; set; } = "Next year";

    /// <summary>What a screen reader says on the scheduler's arrow back.</summary>
    public string Earlier { get; set; } = "Earlier";

    /// <summary>What a screen reader says on the scheduler's arrow forward.</summary>
    public string Later { get; set; } = "Later";

    /// <summary>The scheduler shows a month.</summary>
    public string Month { get; set; } = "Month";

    /// <summary>The scheduler shows a week.</summary>
    public string Week { get; set; } = "Week";

    /// <summary>The scheduler shows a day.</summary>
    public string Day { get; set; } = "Day";

    /// <summary>In the scheduler, beside what has no hour.</summary>
    public string AllDay { get; set; } = "All day";

    /// <summary>The scheduler's switch that shows Saturday and Sunday.</summary>
    public string Weekends { get; set; } = "Weekends";

    /// <summary>Under a full day of the scheduler; {0} is how many are not shown.</summary>
    public string MoreItems { get; set; } = "+{0} more";

    /// <summary>What a screen reader says on the funnel in a header, before what it filters.</summary>
    public string Filter { get; set; } = "Filter";

    internal DateOnly DayNow(TimeProvider time) =>
        DateOnly.FromDateTime((TimeZone is null ? time.GetLocalNow() : TimeZoneInfo.ConvertTime(time.GetUtcNow(), TimeZone)).DateTime);
}
