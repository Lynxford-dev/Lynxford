using System.Globalization;
using Mediator;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// Tasks on a calendar: a month, a week or a day by hours, with or without weekends. What it shows comes from the page
/// (<see cref="Items"/>) or from an operation asked for the days in sight (<see cref="Operation"/>). A finger or the keyboard
/// cannot drag, so the day must also be possible to change in what <see cref="OnOpen"/> opens.
/// </summary>
/// <typeparam name="T">One task.</typeparam>
public sealed partial class LynxScheduler<T> : ComponentBase where T : class
{
    // Where a task was dropped: it stands there until the page has saved the move.
    private readonly Dictionary<T, (DateOnly Day, TimeOnly? Time)> moving = [];
    private (LynxSchedulerView View, DateOnly? Date, bool Weekends)? given;
    private LynxLoad<IReadOnlyList<T>>? load;
    private LynxSchedulerView view;
    private IReadOnlyList<T> shown = [];
    private DateOnly date;
    private bool weekends;
    private T? held;
    // The day whose tasks are all shown, however many.
    private DateOnly? unfolded;
    // Which way the user turned the page, for the animation.
    private int turn;

    [Inject] private TimeProvider Clock { get; set; } = default!;
    [Inject] private PageGuard Guard { get; set; } = default!;

    /// <summary>The tasks, when the page has them.</summary>
    [Parameter] public IReadOnlyList<T>? Items { get; set; }

    /// <summary>
    /// Asks for the tasks of the days in sight: <c>q => new ListTasks(q.From, q.To, assignee)</c>. It is asked again when the
    /// operation is no longer equal to the last one: another month, another filter.
    /// </summary>
    [Parameter] public Func<LynxSchedulerQuery, IQuery<Result<IReadOnlyList<T>>>>? Operation { get; set; }

    /// <summary>The day of a task: <c>t => t.DueDate</c>.</summary>
    [Parameter, EditorRequired] public Func<T, DateOnly> Day { get; set; } = default!;

    /// <summary>Its hour; null is the whole day. Without this parameter a week has no hours.</summary>
    [Parameter] public Func<T, TimeOnly?>? Time { get; set; }

    /// <summary>A month, a week or a day: <c>@bind-View</c>.</summary>
    [Parameter] public LynxSchedulerView View { get; set; }

    /// <summary>Set by <c>@bind-View</c>.</summary>
    [Parameter] public EventCallback<LynxSchedulerView> ViewChanged { get; set; }

    /// <summary>A day inside what is shown: <c>@bind-Date</c>. Today when not given.</summary>
    [Parameter] public DateOnly? Date { get; set; }

    /// <summary>Set by <c>@bind-Date</c>.</summary>
    [Parameter] public EventCallback<DateOnly?> DateChanged { get; set; }

    /// <summary>
    /// Whether Saturday and Sunday are shown: <c>@bind-Weekends</c>. Without them the other days are wider, and the user's switch
    /// that brings them back says how many tasks they hold.
    /// </summary>
    [Parameter] public bool Weekends { get; set; } = true;

    /// <summary>Set by <c>@bind-Weekends</c>.</summary>
    [Parameter] public EventCallback<bool> WeekendsChanged { get; set; }

    /// <summary>The first hour of a day. An earlier task adds its own.</summary>
    [Parameter] public int FromHour { get; set; } = 8;

    /// <summary>The hour a day ends at. A later task adds its own.</summary>
    [Parameter] public int ToHour { get; set; } = 20;

    /// <summary>How many tasks a day of a month shows before "+3 more".</summary>
    [Parameter] public int MaxItems { get; set; } = 4;

    /// <summary>A click on a task.</summary>
    [Parameter] public EventCallback<T> OnOpen { get; set; }

    /// <summary>A click on an empty place: a new task for that day, and hour if the place has one.</summary>
    [Parameter] public EventCallback<(DateOnly Day, TimeOnly? Time)> OnSlot { get; set; }

    /// <summary>
    /// A task was dropped on another day or hour: save it, then <see cref="ReloadAsync"/> or give new items. Until this ends the
    /// task stands there. In a month a task keeps its hour. Without this parameter nothing can be dragged.
    /// </summary>
    [Parameter] public EventCallback<(T Item, DateOnly Day, TimeOnly? Time)> OnMoved { get; set; }

    /// <summary>Whether the user may move this task. Any task when not given.</summary>
    [Parameter] public Func<T, bool>? CanMove { get; set; }

    /// <summary>CSS classes of a task: <c>lynx-tone--danger</c> and the like colour its edge.</summary>
    [Parameter] public Func<T, string?>? ItemClass { get; set; }

    /// <summary>The task, after its hour.</summary>
    [Parameter] public RenderFragment<T>? ChildContent { get; set; }

    /// <summary>As high as its parent, which needs a height or is a flex column.</summary>
    [Parameter] public bool Fill { get; set; }

    /// <summary>CSS classes.</summary>
    [Parameter] public string? Class { get; set; }

    /// <summary>HTML attributes.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? Attributes { get; set; }

    private DateTimeFormatInfo Format => DateText.Gregorian(Texts.Culture);

    // Asked each time: the page may stay open overnight.
    private DateOnly Today => Texts.DayNow(Clock);

    private LynxSchedulerQuery Range
    {
        get
        {
            if (view == LynxSchedulerView.Day) return new(date, date);
            if (view == LynxSchedulerView.Week) return new(WeekOf(date), WeekOf(date).AddDays(6));
            var first = LynxCalendar.FirstOf(date);
            return new(WeekOf(first), WeekOf(first.AddMonths(1).AddDays(-1)).AddDays(6));
        }
    }

    private string Title
    {
        get
        {
            if (view == LynxSchedulerView.Month) return LynxCalendar.TitleOf(date, Texts.Culture);
            if (view == LynxSchedulerView.Day) return date.ToString("D", Format);
            var days = Days();
            // "21 – 25 December" where the day comes first, and in one month.
            var from = days[0].Month == days[^1].Month && Format.MonthDayPattern.StartsWith('d') ? "%d" : "M";
            return $"{days[0].ToString(from, Format)} – {days[^1].ToString("M", Format)} {days[^1].Year}";
        }
    }

    /// <summary>Asks the operation again, after a change. The tasks stay on the screen meanwhile.</summary>
    public Task ReloadAsync() => load?.ReloadAsync() ?? Task.CompletedTask;

    /// <inheritdoc />
    protected override void OnInitialized() => date = Today;

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (Items is null == Operation is null)
            throw new InvalidOperationException($"{nameof(LynxScheduler<>)} needs either {nameof(Items)} or {nameof(Operation)}.");
        if (Items is not null) shown = Items;
        // Only what the page has changed: the rest is where the user left it, bound or not.
        if (given?.View != View) view = View;
        if (given?.Date != Date) date = Date ?? Today;
        if (given?.Weekends != Weekends) weekends = Weekends;
        given = (View, Date, Weekends);
    }

    private DateOnly WeekOf(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek - (int)Format.FirstDayOfWeek + 7) % 7));

    private bool Outside(DateOnly day) => view == LynxSchedulerView.Month && day.Month != date.Month;

    private bool Hidden(DateOnly day) => !weekends && view != LynxSchedulerView.Day && LynxCalendar.Weekend(day);

    private List<DateOnly> Days() =>
        [.. Enumerable.Range(Range.From.DayNumber, Range.To.DayNumber - Range.From.DayNumber + 1).Select(DateOnly.FromDayNumber).Where(d => !Hidden(d))];

    // Without weekends the first or the last week may have no day of this month left.
    private IEnumerable<DateOnly[]> Weeks() => Days().Chunk(weekends ? 7 : 5).Where(week => !week.All(Outside));

    // From the first hour to the last, and further when a task is out of them: it must not be lost.
    private IEnumerable<int> Hours(ILookup<DateOnly, T> tasks)
    {
        if (Time is null) return [];
        var taken = Days().SelectMany(d => tasks[d]).Select(t => PlaceOf(t).Time?.Hour).OfType<int>().ToList();
        var from = taken.Append(FromHour).Min();
        return Enumerable.Range(from, taken.Append(ToHour - 1).Max() - from + 1);
    }

    private int HiddenCount() =>
        shown.Select(i => PlaceOf(i).Day).Count(d => d >= Range.From && d <= Range.To && Hidden(d) && !Outside(d));

    private (DateOnly Day, TimeOnly? Time) PlaceOf(T item) => moving.TryGetValue(item, out var to) ? to : (Day(item), Time?.Invoke(item));

    private bool Movable(T item) => OnMoved.HasDelegate && !moving.ContainsKey(item) && CanMove?.Invoke(item) != false;

    private Task TurnAsync(int step)
    {
        turn = step;
        var to = date;
        do
        {
            to = view switch
            {
                LynxSchedulerView.Month => LynxCalendar.FirstOf(to).AddMonths(step),
                LynxSchedulerView.Week => to.AddDays(7 * step),
                _ => to.AddDays(step),
            };
        } while (view == LynxSchedulerView.Day && !weekends && LynxCalendar.Weekend(to));
        return GoAsync(to);
    }

    private async Task GoAsync(DateOnly to)
    {
        date = to;
        unfolded = null;
        await Guard.RunAsync(() => DateChanged.InvokeAsync(to), nameof(DateChanged));
    }

    private Task TodayAsync()
    {
        turn = 0;
        return GoAsync(Today);
    }

    private Task OpenDayAsync(DateOnly day) => ShowAsync(LynxSchedulerView.Day, day);

    // From this month to its current week, not to its first one.
    private Task LookAsync(LynxSchedulerView to) =>
        ShowAsync(to, view == LynxSchedulerView.Month && !Outside(Today) && Today.Year == date.Year ? Today : date);

    private async Task ShowAsync(LynxSchedulerView to, DateOnly day)
    {
        turn = 0;
        view = to;
        var moved = day != date;
        // Before the page hears of the view: what it draws then is already the right days.
        date = day;
        await Guard.RunAsync(() => ViewChanged.InvokeAsync(to), nameof(ViewChanged));
        if (moved) await GoAsync(day);
    }

    private async Task ToggleWeekendsAsync(bool shown)
    {
        turn = 0;
        weekends = shown;
        await Guard.RunAsync(() => WeekendsChanged.InvokeAsync(shown), nameof(WeekendsChanged));
    }

    private async Task DropAsync(DateOnly day, TimeOnly? hour)
    {
        if (held is not { } item || !Movable(item)) return;
        held = null;
        var old = PlaceOf(item);
        // A month has no hours, and within one hour 9:30 stays 9:30.
        var time = view == LynxSchedulerView.Month || (hour is not null && old.Time?.Hour == hour.Value.Hour) ? old.Time : hour;
        if ((day, time) == old) return;
        moving[item] = (day, time);
        try
        {
            await Guard.RunAsync(() => OnMoved.InvokeAsync((item, day, time)), nameof(OnMoved));
        }
        finally
        {
            moving.Remove(item);
        }
    }
}
