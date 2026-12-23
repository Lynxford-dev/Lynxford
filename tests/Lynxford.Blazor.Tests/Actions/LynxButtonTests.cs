using Bunit;

namespace Lynxford.Blazor.Tests;

public sealed class LynxButtonTests : BunitContext
{
    public LynxButtonTests() => Services.AddLynxfordBlazor();

    [Fact]
    public void Dense_is_a_look_of_a_button_a_field_a_dropdown_and_a_filter()
    {
        Assert.Contains("lynx-dense", Render<LynxButton>(p => p.Add(b => b.Dense, true)).Find("button").ClassList);
        Assert.Contains("lynx-dense", Render<LynxTextField>(p => p.Add(f => f.Dense, true)).Find(".lynx-field").ClassList);
        Assert.Contains("lynx-dense", Render<LynxDropdown>(p => p.Add(d => d.Dense, true)).Find("button").ClassList);
        Assert.Contains("lynx-dense", Render<LynxFilter<int>>(p => p.Add(f => f.Dense, true)).Find("button").ClassList);
        Assert.DoesNotContain("lynx-dense", Render<LynxButton>().Find("button").ClassList);
    }

    [Fact]
    public async Task While_the_work_runs_the_button_is_busy_and_takes_no_second_click()
    {
        using var done = new SemaphoreSlim(0);
        var runs = 0;
        var button = Render<LynxButton>(p => p.Add(b => b.OnClick, async () =>
        {
            runs++;
            await done.WaitAsync();
        }));

        var first = button.Find("button").ClickAsync(new());
        Assert.Equal("true", button.Find("button").GetAttribute("aria-busy"));
        await button.Find("button").ClickAsync(new());
        done.Release();
        await first;

        Assert.Equal(1, runs);
        Assert.False(button.Find("button").HasAttribute("aria-busy"));
        Assert.False(button.Find("button").HasAttribute("disabled"));
    }

    [Fact]
    public void It_does_not_send_a_form_unless_told_to()
    {
        Assert.Equal("button", Render<LynxButton>().Find("button").GetAttribute("type"));
    }
}
