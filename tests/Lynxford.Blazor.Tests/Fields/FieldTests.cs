using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using Lynxford.Operations;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Blazor.Tests;

/// <summary>What each field does with its value inside a form that fills a <see cref="BookVisit"/>.</summary>
public sealed class FieldTests : BunitContext
{
    private readonly VisitServer server = new();

    public FieldTests()
    {
        Services.AddMediator((Mediator.MediatorOptions o) => o.ServiceLifetime = ServiceLifetime.Scoped);
        Services.AddOperationScopes();
        Services.AddLynxfordBlazor();
        Services.AddSingleton(server);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task A_number_is_read_and_shown_in_its_format()
    {
        var page = Render<BookVisitForm>();

        await TypeAsync(page, "Price", "1234,5");

        Assert.Equal(1234.5m, page.Instance.Command.Price);
        Assert.Equal(1234.5m, Read(Control(page, "Price").GetAttribute("value")));
    }

    [Fact]
    public async Task A_text_that_is_not_a_number_stays_on_screen_and_is_not_sent()
    {
        var page = Render<BookVisitForm>();

        await TypeAsync(page, "Price", "abc");

        Assert.Equal("Enter a number.", Help(page, "Price"));
        Assert.Equal("abc", Control(page, "Price").GetAttribute("value"));
        Assert.Null(await page.InvokeAsync(page.Instance.Form.SaveAsync));
        Assert.Empty(server.Booked);
        Assert.Contains("Price", page.Find(".lynx-form-errors").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_live_number_is_put_into_its_format_only_when_the_user_leaves()
    {
        decimal? given = null;
        IRenderedComponent<LynxNumberField<decimal?>> field = null!;
        field = Render<LynxNumberField<decimal?>>(p => p.Add(x => x.Live, true).Add(x => x.Format, "N2")
            .Add(x => x.ValueChanged, v => given = v));

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "12," });
        field.Render(p => p.Add(x => x.Value, given));
        Assert.Equal((12m, "12,"), (given, field.Find("input").GetAttribute("value")));

        await field.Find("input").FocusOutAsync(new());
        Assert.Equal(12m.ToString("N2", CultureInfo.CurrentCulture), field.Find("input").GetAttribute("value"));
    }

    [Fact]
    public async Task A_corrected_number_is_sent_even_when_it_is_the_same_as_before()
    {
        var page = Render<BookVisitForm>();
        await TypeAsync(page, "Price", "5");
        await TypeAsync(page, "Price", "5x");

        await TypeAsync(page, "Price", "5");

        Assert.Equal("", Help(page, "Price"));
        Assert.NotNull(await page.InvokeAsync(page.Instance.Form.SaveAsync));
    }

    [Fact]
    public async Task A_date_is_read_as_people_type_it_and_a_time_comes_from_the_browser()
    {
        var page = Render<BookVisitForm>();

        await TypeAsync(page, "Date", DateText.Show(new(2026, 12, 31), CultureInfo.CurrentCulture));
        await PickAsync(page, "Time", new() { Value = "09:30" });

        Assert.Equal(new DateOnly(2026, 12, 31), page.Instance.Command.Date);
        Assert.Equal(new TimeOnly(9, 30), page.Instance.Command.Time);
        Assert.Equal(DateText.Show(new(2026, 12, 31), CultureInfo.CurrentCulture), Control(page, "Date").GetAttribute("value"));
        Assert.Equal(("time", "09:30"), (Control(page, "Time").GetAttribute("type"), Control(page, "Time").GetAttribute("value")));
    }

    [Fact]
    public async Task Half_a_date_or_time_is_an_error_and_an_emptied_date_is_null()
    {
        var page = Render<BookVisitForm>();

        await TypeAsync(page, "Date", "31");
        Assert.Equal("Enter a whole date.", Help(page, "Date"));
        Assert.Equal("31", Control(page, "Date").GetAttribute("value"));
        Assert.Null(await page.InvokeAsync(page.Instance.Form.SaveAsync));
        await TypeAsync(page, "Date", "");
        Assert.Equal("", Help(page, "Date"));
        Assert.Null(page.Instance.Command.Date);

        await PickAsync(page, "Time", new() { Half = true });
        Assert.Equal("Enter hours and minutes.", Help(page, "Time"));
    }

    [Fact]
    public async Task A_typed_day_off_is_refused_like_a_clicked_one()
    {
        DateOnly? picked = null;
        var field = Render<LynxDateField<DateOnly?>>(p => p.Add(x => x.Off, LynxCalendar.Weekend).Add(x => x.ValueChanged, d => picked = d));

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "2026-02-28" });
        Assert.Contains("This day cannot be chosen.", field.Markup, StringComparison.Ordinal);
        Assert.Null(picked);

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "2026-02-27" });
        Assert.Equal(new DateOnly(2026, 2, 27), picked);
    }

    [Fact]
    public async Task A_select_that_has_no_value_does_not_look_as_if_the_first_option_were_chosen()
    {
        var page = Render<BookVisitForm>();
        Assert.True(Control(page, "Doctor").Children[0].HasAttribute("hidden"));

        await TypeAsync(page, "Doctor", "0:Ann");

        Assert.Equal(BookVisitForm.Ann, page.Instance.Command.DoctorId);
        Assert.Equal(2, Control(page, "Doctor").ChildElementCount);
    }

    [Fact]
    public async Task A_choice_from_a_list_that_has_changed_meanwhile_is_not_taken_for_another_option()
    {
        int? city = 1;
        var select = Render<LynxSelect<int?>>(p => p
            .Add(x => x.Value, city)
            .Add(x => x.ValueChanged, v => city = v)
            .Add(x => x.Options, [new(1, "Kyiv"), new(2, "Lviv"), new(3, "Odesa")]));
        var (lviv, odesa) = (select.FindAll("option")[1].GetAttribute("value"), select.FindAll("option")[2].GetAttribute("value"));

        // The country was changed, and the choice made from the old list arrives after that.
        select.Render(p => p.Add(x => x.Options, [new(1, "Kyiv"), new(20, "Warsaw")]));
        await select.Find("select").ChangeAsync(new ChangeEventArgs { Value = lviv });
        await select.Find("select").ChangeAsync(new ChangeEventArgs { Value = odesa });

        Assert.Equal(1, city);
    }

    [Fact]
    public async Task A_select_with_an_empty_line_can_take_the_choice_back()
    {
        var page = Render<BookVisitForm>(p => p.Add(x => x.Empty, "Nobody"));
        await TypeAsync(page, "Doctor", "0:Ann");

        await TypeAsync(page, "Doctor", "");

        Assert.Null(page.Instance.Command.DoctorId);
        Assert.Equal("Nobody", Control(page, "Doctor").Children[0].TextContent);
    }

    [Fact]
    public async Task A_choice_has_one_value_and_chips_have_any_number()
    {
        var page = Render<BookVisitForm>();

        await ClickAsync(page, "Repeated");
        await ClickAsync(page, "Mon");
        await ClickAsync(page, "Fri");
        await ClickAsync(page, "Mon");
        await ClickAsync(page, "Dan");
        await ClickAsync(page, "Eve");
        await ClickAsync(page, "Dan");

        var command = page.Instance.Command;
        Assert.Equal((VisitKind.Repeated, WeekDays.Friday), (command.Kind, command.Days));
        Assert.Equal(["eve"], command.Helpers);
    }

    [Fact]
    public async Task A_checkbox_shows_its_hint_and_gives_its_value()
    {
        var page = Render<BookVisitForm>();
        Assert.Contains("in full", page.Markup, StringComparison.Ordinal);

        await page.Find(".lynx-check input").ChangeAsync(new ChangeEventArgs { Value = true });

        Assert.True(page.Instance.Command.Paid);
    }

    [Fact]
    public async Task A_field_of_the_pages_own_is_unknown_to_the_form()
    {
        var page = Render<BookVisitForm>();

        await TypeAsync(page, "Search", "x");

        Assert.NotNull(await page.InvokeAsync(page.Instance.Form.SaveAsync));
    }

    [Fact]
    public void A_choice_keeps_a_line_for_an_error_only_when_nothing_was_chosen_at_first()
    {
        var page = Render<BookVisitForm>();

        Assert.Empty(page.FindComponent<LynxChoice<VisitKind>>().FindAll(".lynx-help"));
        Assert.Single(page.FindComponent<LynxSelect<Guid?>>().FindAll(".lynx-help"));
    }

    [Fact]
    public async Task A_field_works_without_a_form()
    {
        string? typed = null;
        var field = Render<LynxTextField>(p => p.Add(x => x.ValueChanged, v => typed = v).AddUnmatched("placeholder", "Name"));

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "Ann" });

        Assert.Equal("Ann", typed);
        Assert.Equal("Name", field.Find("input").GetAttribute("placeholder"));
        Assert.Empty(field.FindAll(".lynx-help"));
    }

    [Fact]
    public async Task An_option_the_page_did_not_accept_does_not_stay_chosen()
    {
        var field = Render<LynxChoice<int>>(p => p.Add(x => x.Value, 1).Add(x => x.Options, [new(1, "One"), new(2, "Two")]));
        await field.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "on" });

        await field.WaitForAssertionAsync(() => Assert.Equal(1, field.Instance.Drawn));
        Assert.True(field.FindAll("input")[0].HasAttribute("checked"));
    }

    [Fact]
    public async Task An_accepted_option_keeps_its_input_and_so_the_focus()
    {
        var page = Render<BookVisitForm>();
        await ClickAsync(page, "Repeated");

        var choice = page.FindComponent<LynxChoice<VisitKind>>().Instance;
        Assert.Equal((VisitKind.Repeated, 0), (choice.Value, choice.Drawn));
    }

    [Fact]
    public async Task A_number_that_may_be_a_thousand_is_asked_about_and_not_guessed()
    {
        Services.GetRequiredService<LynxTexts>().Culture = CultureInfo.GetCultureInfo("en-US");
        decimal? given = null;
        var field = Render<LynxNumberField<decimal?>>(p => p.Add(x => x.ValueChanged, v => given = v));

        await field.Find("input").ChangeAsync(new ChangeEventArgs { Value = "1,234" });

        Assert.Null(given);
        Assert.Equal("Write thousands without a comma or a dot.", field.Find(".lynx-help").TextContent);
    }

    [Fact]
    public void A_group_of_inputs_may_be_named_by_the_page()
    {
        var field = Render<LynxChoice<int>>(p => p.Add(x => x.Options, [new(1, "One")]).AddUnmatched("aria-label", "Size"));

        Assert.Equal("Size", field.Find("fieldset").GetAttribute("aria-label"));
    }

    [Fact]
    public void A_locked_field_says_so_to_the_browser()
    {
        var date = Render<LynxDateField<DateOnly?>>(p => p.Add(x => x.ReadOnly, true));
        Assert.True(date.Find("input").HasAttribute("readonly"));
        Assert.True(date.Find(".lynx-date__open").HasAttribute("disabled"));

        Assert.True(Render<LynxTextField>(p => p.Add(x => x.Disabled, true)).Find("input").HasAttribute("disabled"));
        Assert.True(Render<LynxChoice<int>>(p => p.Add(x => x.Options, []).Add(x => x.Disabled, true)).Find("fieldset").HasAttribute("disabled"));
        Assert.False(Render<LynxTextField>().Find("input").HasAttribute("disabled"));
    }

    private static decimal? Read(string? text) => NumberText.TryRead<decimal?>(text, out var number) ? number : null;

    private static Task TypeAsync(IRenderedComponent<BookVisitForm> page, string label, string text) =>
        Control(page, label).ChangeAsync(new ChangeEventArgs { Value = text });

    private static Task PickAsync(IRenderedComponent<BookVisitForm> page, string label, LynxDateEventArgs e) =>
        Control(page, label).TriggerEventAsync("onlynxdate", e);

    private static Task ClickAsync(IRenderedComponent<BookVisitForm> page, string option) =>
        page.FindAll("fieldset label").Single(l => l.TextContent.Trim() == option).QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = "on" });

    private static IElement Control(IRenderedComponent<BookVisitForm> page, string label) =>
        page.Find($"#{page.FindAll("label[for]").Single(l => l.TextContent == label).GetAttribute("for")}");

    private static string Help(IRenderedComponent<BookVisitForm> page, string label) =>
        page.Find($"#{Control(page, label).GetAttribute("aria-describedby")}").TextContent;
}
