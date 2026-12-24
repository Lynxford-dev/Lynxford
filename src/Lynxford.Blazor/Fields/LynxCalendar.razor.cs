using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// A month to pick a day from, in the page's language and with its first day of the week. <see cref="LynxDateField{T}"/> opens
/// one; on a page of its own it stands as it is. The arrows move by a day and a week, PageUp and PageDown by a month.
/// </summary>
public sealed partial class LynxCalendar : ComponentBase
{
    private DateOnly month;
    private DateOnly? known;
    private bool months;
    // Which way the user turned the page, for the animation.
    private int turn;

    [Inject] private TimeProvider Time { get; set; } = default!;

    /// <summary>The chosen day: <c>@bind-Value</c>.</summary>
    [Parameter] public DateOnly? Value { get; set; }

    /// <summary>Set by <c>@bind-Value</c>.</summary>
    [Parameter] public EventCallback<DateOnly?> ValueChanged { get; set; }

    /// <summary>The first day that can be chosen.</summary>
    [Parameter] public DateOnly? Min { get; set; }

    /// <summary>The last day that can be chosen.</summary>
    [Parameter] public DateOnly? Max { get; set; }

    /// <summary>Days that cannot be chosen: <c>Off="LynxCalendar.Weekend"</c>, or the app's own holidays.</summary>
    [Parameter] public Func<DateOnly, bool>? Off { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    // Asked each time: the page may stay open overnight.
    private DateOnly Today => Texts.DayNow(Time);

    private DateTimeFormatInfo Format => DateText.Gregorian(Texts.Culture);

    private string Title => TitleOf(month, Texts.Culture);

    /// <summary>The day Tab stops at.</summary>
    private DateOnly Focus => Value is { } v && InMonth(v) ? v : InMonth(Today) ? Today : month;

    /// <summary>Saturday or Sunday; for <see cref="Off"/>.</summary>
    public static bool Weekend(DateOnly day) => day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    internal static string TitleOf(DateOnly month, CultureInfo culture)
    {
        var title = DateText.Gregorian(culture).MonthNames[month.Month - 1];
        return $"{char.ToUpper(title[0], culture)}{title[1..]} {month.Year}";
    }

    internal static bool CanPick(DateOnly day, DateOnly? min, DateOnly? max, Func<DateOnly, bool>? off) =>
        !(day < min) && !(day > max) && off?.Invoke(day) != true;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        month = FirstOf(Today);
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (Value == known) return;
        known = Value;
        if (Value is { } value) month = FirstOf(value);
    }

    internal static DateOnly FirstOf(DateOnly day) => new(day.Year, day.Month, 1);

    private bool InMonth(DateOnly day) => FirstOf(day) == month;

    // Six weeks always, so that the calendar does not jump in height from month to month.
    private IEnumerable<DateOnly> Days()
    {
        var before = ((int)month.DayOfWeek - (int)Format.FirstDayOfWeek + 7) % 7;
        return Enumerable.Range(0, 42)
            .Select(i => month.DayNumber - before + i)
            .Where(n => n >= DateOnly.MinValue.DayNumber && n <= DateOnly.MaxValue.DayNumber)
            .Select(DateOnly.FromDayNumber);
    }

    private void Turn(int step)
    {
        var next = month.Year * 12 + month.Month - 1 + (months ? step * 12 : step);
        if (next is < 12 or >= 120000) return;
        turn = step;
        month = new(next / 12, next % 12 + 1, 1);
    }

    private void Open(DateOnly first)
    {
        turn = 0;
        month = first;
        months = false;
    }

    private Task PickAsync(DateOnly day) => CanPick(day, Min, Max, Off) ? ValueChanged.InvokeAsync(day) : Task.CompletedTask;
}
