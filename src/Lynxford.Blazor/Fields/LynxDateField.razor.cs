using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// A date (<c>DateOnly</c>, <c>DateTime</c>), typed or picked from a <see cref="LynxCalendar"/>, or a time of day (<c>TimeOnly</c>).
/// Nullable for a field that may stay empty. The dots between day, month and year put themselves.
/// </summary>
/// <typeparam name="T">The value's type.</typeparam>
public sealed partial class LynxDateField<T> : LynxTextInput<T>
{
    private static readonly Type Kind = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
    private static readonly bool IsTime = Kind == typeof(TimeOnly);
    private string? typed;
    private bool open;

    [Inject] private LynxTexts Texts { get; set; } = default!;

    /// <summary>The first day that can be chosen.</summary>
    [Parameter] public DateOnly? Min { get; set; }

    /// <summary>The last day that can be chosen.</summary>
    [Parameter] public DateOnly? Max { get; set; }

    /// <summary>Days that cannot be chosen: <c>Off="LynxCalendar.Weekend"</c>, or the app's own holidays.</summary>
    [Parameter] public Func<DateOnly, bool>? Off { get; set; }

    private string? Text => Unreadable is null ? Day is { } day ? DateText.Show(day, Texts.Culture) : null : typed;

    // The letters for day, month and year in the user's language, in the order of the date.
    private string Placeholder => string.Concat(DateText.Pattern(Texts.Culture).Select(c => c switch
    {
        'd' => Texts.DayMonthYear[0],
        'M' => Texts.DayMonthYear[1],
        'y' => Texts.DayMonthYear[2],
        _ => c,
    }));

    private DateOnly? Day => Value switch
    {
        DateOnly day => day,
        DateTime moment => DateOnly.FromDateTime(moment),
        _ => null,
    };

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        base.OnInitialized();
        if (!IsTime && Kind != typeof(DateOnly) && Kind != typeof(DateTime))
            throw new InvalidOperationException($"{nameof(LynxDateField<>)} \"{Label}\" holds a DateOnly, a DateTime or a TimeOnly, not a {Kind.Name}.");
    }

    private Task ReadAsync(string? text)
    {
        typed = text;
        if (string.IsNullOrWhiteSpace(text)) return default(T) is null ? SetAsync(default) : RejectAsync(Texts.NotADate);
        if (!DateText.TryRead(text, Texts.Culture, out var day)) return RejectAsync(Texts.NotADate);
        return LynxCalendar.CanPick(day, Min, Max, Off) ? SetAsync(From(day)) : RejectAsync(Texts.DayIsOff);
    }

    private Task PickAsync(DateOnly? day)
    {
        open = false;
        return SetOrRedrawAsync(day is { } picked ? From(picked) : default);
    }

    // Only the day is chosen here: the time of a DateTime, and what it is counted from, stay.
    private T From(DateOnly day) => (T)(Kind != typeof(DateTime) ? (object)day
        : Value is DateTime before ? day.ToDateTime(TimeOnly.FromDateTime(before), before.Kind) : day.ToDateTime(TimeOnly.MinValue));

    // HTML's own format, whatever the language of the page.
    private static string? ShowTime(T? value) => (value as IFormattable)?.ToString("HH:mm", CultureInfo.InvariantCulture);

    private Task ReadTimeAsync(LynxDateEventArgs e)
    {
        if (!e.Half && string.IsNullOrEmpty(e.Value) && default(T) is null) return SetOrRedrawAsync(default);
        return !e.Half && BindConverter.TryConvertTo<T>(e.Value, CultureInfo.InvariantCulture, out var value)
            ? SetOrRedrawAsync(value)
            : RejectAsync(Texts.NotATime);
    }
}
