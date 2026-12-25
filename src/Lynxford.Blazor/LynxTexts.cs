using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace Lynxford.Blazor;

/// <summary>What the components say to the user, set once in <see cref="LynxfordBlazorExtensions.AddLynxfordBlazor"/>.</summary>
public sealed class LynxTexts
{
    private static readonly ResourceManager English = new("Lynxford.Blazor.Texts", typeof(LynxTexts).Assembly);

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
    public string CheckFields { get => field ?? Say(); set; }

    /// <summary>Someone else saved the record while the user was editing it.</summary>
    public string Conflict { get => field ?? Say(); set; }

    /// <summary>What it means, under the title of the dialog after a conflict.</summary>
    public string ConflictHelp { get => field ?? Say(); set; }

    /// <summary>The question above the two answers.</summary>
    public string ConflictQuestion { get => field ?? Say(); set; }

    /// <summary>Replaces what the user typed with the saved record.</summary>
    public string TakeFresh { get => field ?? Say(); set; }

    /// <summary>What becomes of the user's own changes then.</summary>
    public string TakeFreshHelp { get => field ?? Say(); set; }

    /// <summary>Saves what the user typed over the other person's version.</summary>
    public string KeepMine { get => field ?? Say(); set; }

    /// <summary>What becomes of the other person's changes then.</summary>
    public string KeepMineHelp { get => field ?? Say(); set; }

    /// <summary>Closes that dialog without a decision.</summary>
    public string BackToForm { get => field ?? Say(); set; }

    /// <summary>In the form, while the user has not decided yet.</summary>
    public string NotSaved { get => field ?? Say(); set; }

    /// <summary>Under a number field, when what was typed is not a number.</summary>
    public string NotANumber { get => field ?? Say(); set; }

    /// <summary>Under a number field, when a comma or a dot may stand between thousands or before a fraction: "1,234".</summary>
    public string UnclearNumber { get => field ?? Say(); set; }

    /// <summary>Under a date field, when only a part of the date is filled in or there is no such day.</summary>
    public string NotADate { get => field ?? Say(); set; }

    /// <summary>Under a time field, when only a part of the time is filled in.</summary>
    public string NotATime { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on a ✕.</summary>
    public string Close { get => field ?? Say(); set; }

    /// <summary>The button of a question that does nothing.</summary>
    public string Cancel { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the three dots of a menu.</summary>
    public string Menu { get => field ?? Say(); set; }

    /// <summary>Takes all the ticks of a filter off.</summary>
    public string Clear { get => field ?? Say(); set; }

    /// <summary>In the list of a search field.</summary>
    public string NothingFound { get => field ?? Say(); set; }

    /// <summary>In the list of a search field that has nothing to offer until something is typed.</summary>
    public string TypeToSearch { get => field ?? Say(); set; }

    /// <summary>After a dialog broke and was closed.</summary>
    public string DialogBroke { get => field ?? Say(); set; }

    /// <summary>When an operation broke: no connection to the database, a bug. The details are in the log.</summary>
    public string Failed { get => field ?? Say(); set; }

    /// <summary>A form was saved, and what the page did after that broke.</summary>
    public string SavedButBroken { get => field ?? Say(); set; }

    /// <summary>The button under a part of the page that did not load.</summary>
    public string TryAgain { get => field ?? Say(); set; }

    /// <summary>Someone else changed the record before this action.</summary>
    public string ChangedMeanwhile { get => field ?? Say(); set; }

    /// <summary>Under a loader.</summary>
    public string Loading { get => field ?? Say(); set; }

    /// <summary>In a place to drop files.</summary>
    public string DropFiles { get => field ?? Say(); set; }

    /// <summary>Under it; {0} is the file's name.</summary>
    public string WrongFile { get => field ?? Say(); set; }

    /// <summary>Under it; {0} is the file's name, {1} the limit in megabytes.</summary>
    public string FileTooBig { get => field ?? Say(); set; }

    /// <summary>Under it; {0} is the limit.</summary>
    public string TooManyFiles { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the pager.</summary>
    public string Pages { get => field ?? Say(); set; }

    /// <summary>In the pager: from {0} to {1} of {2}.</summary>
    public string Range { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the pager's arrow back.</summary>
    public string Previous { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the pager's arrow forward.</summary>
    public string Next { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the tick of a row.</summary>
    public string Select { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the tick over all rows.</summary>
    public string SelectAll { get => field ?? Say(); set; }

    /// <summary>Under a search field when the form is sent with a text that names no option.</summary>
    public string NotOnTheList { get => field ?? Say(); set; }

    /// <summary>Under a date field, when the day is too early, too late or a day off.</summary>
    public string DayIsOff { get => field ?? Say(); set; }

    /// <summary>One letter each for day, month and year, shown in an empty date field: <c>дмг</c>.</summary>
    public string DayMonthYear { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the button of a date field.</summary>
    public string OpenCalendar { get => field ?? Say(); set; }

    /// <summary>The calendar's button for today.</summary>
    public string Today { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the calendar's arrow back.</summary>
    public string PreviousMonth { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the calendar's arrow forward.</summary>
    public string NextMonth { get => field ?? Say(); set; }

    /// <summary>The same, when the calendar shows a year.</summary>
    public string PreviousYear { get => field ?? Say(); set; }

    /// <summary>The same, when the calendar shows a year.</summary>
    public string NextYear { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the scheduler's arrow back.</summary>
    public string Earlier { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the scheduler's arrow forward.</summary>
    public string Later { get => field ?? Say(); set; }

    /// <summary>The scheduler shows a month.</summary>
    public string Month { get => field ?? Say(); set; }

    /// <summary>The scheduler shows a week.</summary>
    public string Week { get => field ?? Say(); set; }

    /// <summary>The scheduler shows a day.</summary>
    public string Day { get => field ?? Say(); set; }

    /// <summary>In the scheduler, beside what has no hour.</summary>
    public string AllDay { get => field ?? Say(); set; }

    /// <summary>The scheduler's switch that shows Saturday and Sunday.</summary>
    public string Weekends { get => field ?? Say(); set; }

    /// <summary>Under a full day of the scheduler; {0} is how many are not shown.</summary>
    public string MoreItems { get => field ?? Say(); set; }

    /// <summary>On the button that folds the menu on the left to its icons, and unfolds it.</summary>
    public string FoldMenu { get => field ?? Say(); set; }

    /// <summary>What a screen reader says on the funnel in a header, before what it filters.</summary>
    public string Filter { get => field ?? Say(); set; }

    internal DateOnly DayNow(TimeProvider time) =>
        DateOnly.FromDateTime((TimeZone is null ? time.GetLocalNow() : TimeZoneInfo.ConvertTime(time.GetUtcNow(), TimeZone)).DateTime);

    // The property's name is the end of its key.
    private static string Say([CallerMemberName] string name = "") => LynxfordTexts.Say(English, "Lynxford.Blazor." + name);
}
