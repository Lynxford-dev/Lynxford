#pragma warning disable VSTHRD003 // The test itself ends the tasks it waits for.
using Bunit;
using Microsoft.AspNetCore.Components.Forms;

namespace Lynxford.Blazor.Tests;

// What the audit of December 2026 found in the fields.
public sealed class FieldEdgeTests : ComponentTest
{
    private enum State { New, Done }

    [Flags]
    private enum Days { None = 0, Saturday = 1, Sunday = 2, Weekend = 3 }

    [Flags]
    private enum Big : ulong { None = 0, Top = 1UL << 63 }

    [Fact]
    public void The_id_of_the_page_is_the_id_of_the_input_and_its_label_points_there()
    {
        var field = Render<LynxTextField>(p => p.Add(x => x.Label, "Email").AddUnmatched("id", "email"));

        Assert.Equal("email", field.Find("input").Id);
        Assert.Equal("email", field.Find("label").GetAttribute("for"));
    }

    [Fact]
    public void The_pages_own_description_stays_beside_the_hint()
    {
        var alone = Render<LynxTextField>(p => p.AddUnmatched("aria-describedby", "mine"));
        var hinted = Render<LynxTextField>(p => p.Add(x => x.Hint, "As in the passport").AddUnmatched("aria-describedby", "mine"));

        Assert.Equal("mine", alone.Find("input").GetAttribute("aria-describedby"));
        Assert.Contains("mine", hinted.Find("input").GetAttribute("aria-describedby")!.Split(' '));
        Assert.Equal(2, hinted.Find("input").GetAttribute("aria-describedby")!.Split(' ').Length);
    }

    [Fact]
    public async Task What_breaks_in_the_page_after_a_new_value_is_told_and_ends_nothing()
    {
        var host = Render<LynxHost>();
        var field = Render<LynxTextField>(p => p.Add(x => x.ValueChanged, _ => throw new InvalidOperationException("page")));

        await field.Find("input").ChangeAsync(Typed("a"));

        await host.WaitForAssertionAsync(() => Assert.Single(host.FindAll(".lynx-toast")));
    }

    [Fact]
    public async Task One_flag_of_a_pair_does_not_lose_the_other()
    {
        Days got = default;
        var field = Render<LynxFlags<Days>>(p => p.Add(x => x.Value, Days.Saturday)
            .Add(x => x.Options, [new(Days.Saturday, "Sat"), new(Days.Weekend, "Weekend")]).Add(x => x.ValueChanged, v => got = v));

        await field.FindAll("input")[1].ChangeAsync(Typed("on"));

        Assert.Equal(Days.Weekend, got);
    }

    [Fact]
    public async Task The_highest_bit_is_a_flag_like_any_other()
    {
        Big got = default;
        var field = Render<LynxFlags<Big>>(p => p.Add(x => x.Options, [new(Big.Top, "Top")]).Add(x => x.ValueChanged, v => got = v));

        await field.Find("input").ChangeAsync(Typed("on"));

        Assert.Equal(Big.Top, got);
    }

    [Fact]
    public void An_empty_line_that_would_mean_the_first_member_of_an_enum_is_refused() =>
        Assert.Throws<InvalidOperationException>(() => Render<LynxSelect<State>>(p => p.Add(x => x.Empty, "Any")
            .Add(x => x.Options, [new(State.New, "New"), new(State.Done, "Done")])));

    [Fact]
    public void A_value_that_is_not_on_the_list_does_not_look_like_an_empty_one()
    {
        var field = Render<LynxSelect<int?>>(p => p.Add(x => x.Value, 77).Add(x => x.Empty, "Not assigned").Add(x => x.Options, [new(1, "Ann")]));

        Assert.NotEqual("", field.Find("select").GetAttribute("value"));
    }

    [Fact]
    public async Task Another_day_keeps_the_time_and_the_kind()
    {
        DateTime got = default;
        var field = Render<LynxDateField<DateTime>>(p => p.Add(x => x.Value, new DateTime(2026, 2, 27, 14, 30, 0, DateTimeKind.Utc)).Add(x => x.ValueChanged, v => got = v));

        await field.Find("input").ChangeAsync(Typed("2026-02-28"));

        Assert.Equal((new DateTime(2026, 2, 28, 14, 30, 0), DateTimeKind.Utc), (got, got.Kind));
    }

    [Fact]
    public void A_date_of_a_type_it_cannot_read_is_refused_at_once() =>
        Assert.Throws<InvalidOperationException>(() => Render<LynxDateField<DateTimeOffset?>>(p => p.Add(x => x.Value, DateTimeOffset.UnixEpoch)));

    [Fact]
    public void An_element_at_the_end_of_several_lines_is_refused_instead_of_lost() =>
        Assert.Throws<InvalidOperationException>(() => Render<LynxTextField>(p => p.Add(x => x.Lines, 3).Add(x => x.End, "<b>unit</b>")));

    [Fact]
    public async Task A_second_file_while_the_first_is_read_breaks_nothing()
    {
        var gate = new TaskCompletionSource();
        var calls = 0;
        var field = Render<LynxFiles>(p => p.Add(x => x.OnFiles, _ =>
        {
            calls++;
            return gate.Task;
        }));
        var input = field.FindComponent<InputFile>().Instance;
        var file = new InputFileChangeEventArgs([new File("a.pdf")]);

        var both = field.InvokeAsync(() => Task.WhenAll(input.OnChange.InvokeAsync(file), input.OnChange.InvokeAsync(file)));
        gate.SetResult();
        await both;

        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Closing_the_window_of_files_without_one_changes_nothing()
    {
        var calls = 0;
        var field = Render<LynxFiles>(p => p.Add(x => x.OnFiles, _ => { calls++; }));

        await field.InvokeAsync(() => field.FindComponent<InputFile>().Instance.OnChange.InvokeAsync(new InputFileChangeEventArgs([])));

        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task A_disabled_field_does_not_take_a_value_that_was_on_its_way()
    {
        string? got = null;
        var field = Render<LynxTextField>(p => p.Add(x => x.Disabled, true).Add(x => x.ValueChanged, v => got = v));

        await field.Find("input").ChangeAsync(Typed("late"));

        Assert.Null(got);
    }

    private sealed class File(string name) : IBrowserFile
    {
        public string Name => name;
        public DateTimeOffset LastModified => DateTimeOffset.UnixEpoch;
        public long Size => 1;
        public string ContentType => "application/pdf";
        public Stream OpenReadStream(long maxAllowedSize, CancellationToken cancellationToken) => new MemoryStream([1]);
    }
}
