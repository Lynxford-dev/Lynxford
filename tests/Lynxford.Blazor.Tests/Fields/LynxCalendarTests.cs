using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

public sealed class LynxCalendarTests : BunitContext
{
    // A Monday.
    private static readonly DateOnly Feb23 = new(2026, 2, 23);
    private readonly CultureInfo before = CultureInfo.CurrentCulture;

    public LynxCalendarTests()
    {
        CultureInfo.CurrentCulture = new("uk-UA");
        Services.AddLynxfordBlazor();
    }

    [Fact]
    public void Today_is_the_day_where_the_users_are()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("Far", TimeSpan.FromHours(14), "Far", "Far");
        var other = TimeZoneInfo.CreateCustomTimeZone("Back", TimeSpan.FromHours(-12), "Back", "Back");
        var texts = Services.GetRequiredService<LynxTexts>();

        texts.TimeZone = zone;
        var far = Today();
        texts.TimeZone = other;

        // 26 hours apart: never the same day.
        Assert.NotEqual(far, Today());

        string? Today() => Render<LynxCalendar>().Find("[aria-current=date]").GetAttribute("data-day");
    }

    [Fact]
    public async Task A_click_picks_the_day()
    {
        DateOnly? picked = null;
        var calendar = Render<LynxCalendar>(p => p.Add(c => c.Value, Feb23).Add(c => c.ValueChanged, d => picked = d));
        Assert.Equal("2026-02-23", calendar.Find("[aria-pressed]").GetAttribute("data-day"));

        await Day(calendar, "2026-02-25").ClickAsync(new());

        Assert.Equal(new DateOnly(2026, 2, 25), picked);
    }

    [Fact]
    public async Task A_day_off_or_out_of_range_cannot_be_picked()
    {
        DateOnly? picked = null;
        var calendar = Render<LynxCalendar>(p => p.Add(c => c.Value, Feb23).Add(c => c.ValueChanged, d => picked = d)
            .Add(c => c.Off, LynxCalendar.Weekend).Add(c => c.Min, new DateOnly(2026, 2, 10)).Add(c => c.Max, new DateOnly(2026, 2, 26)));

        foreach (var day in (string[])["2026-02-28", "2026-02-09", "2026-02-27"])
        {
            Assert.Equal("true", Day(calendar, day).GetAttribute("aria-disabled"));
            await Day(calendar, day).ClickAsync(new());
        }

        Assert.Null(picked);
        Assert.Null(Day(calendar, "2026-02-10").GetAttribute("aria-disabled"));
    }

    [Fact]
    public async Task The_arrows_turn_months_and_the_title_opens_the_year()
    {
        var calendar = Render<LynxCalendar>(p => p.Add(c => c.Value, Feb23));
        Assert.Equal("2026-01-26", calendar.Find("[data-day]").GetAttribute("data-day"));

        await calendar.Find("[data-step='-1']").ClickAsync(new());
        await calendar.Find("[data-step='-1']").ClickAsync(new());
        Assert.Equal("2025-12-01", calendar.Find("[data-day]").GetAttribute("data-day"));

        await calendar.Find(".lynx-calendar__title").ClickAsync(new());
        await calendar.Find("[data-step='1']").ClickAsync(new());
        await calendar.FindAll(".lynx-calendar__months button")[5].ClickAsync(new());
        Assert.Equal("2026-06-01", calendar.Find("[data-day]").GetAttribute("data-day"));
    }

    [Fact]
    public void The_week_begins_as_the_language_has_it()
    {
        CultureInfo.CurrentCulture = new("en-US");
        Assert.Equal("Sun", Render<LynxCalendar>().Find(".lynx-calendar__week span").TextContent);
    }

    protected override void Dispose(bool disposing)
    {
        CultureInfo.CurrentCulture = before;
        base.Dispose(disposing);
    }

    private static AngleSharp.Dom.IElement Day(IRenderedComponent<LynxCalendar> calendar, string day) => calendar.Find($"[data-day='{day}']");
}
