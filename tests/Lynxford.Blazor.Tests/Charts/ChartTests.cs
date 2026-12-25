using Bunit;

namespace Lynxford.Blazor.Tests;

public sealed class ChartTests : BunitContext
{
    public ChartTests() => Services.AddLynxfordBlazor(t => t.Culture = System.Globalization.CultureInfo.GetCultureInfo("en-US"));

    [Theory]
    [InlineData(new double[] { 130, 20 }, "150 100 50 0")]
    [InlineData(new double[] { 1, 0 }, "1 0")]
    [InlineData(new double[] { 0, 0 }, "1 0")]
    [InlineData(new double[] { 0.3, 0.1 }, "0.3 0.2 0.1 0")]
    [InlineData(new double[] { 7300, 10 }, "8,000 6,000 4,000 2,000 0")]
    public void The_axis_goes_from_zero_to_a_round_number(double[] values, string axis) =>
        Assert.Equal(axis, string.Join(' ', Chart(values).FindAll(".lynx-chart__ticks span").Select(t => t.TextContent)));

    [Fact]
    public void An_unknown_value_breaks_the_line_and_is_not_a_zero()
    {
        var chart = Chart([10, 20, null, 30, null, 20, 10]);

        Assert.Equal(2, chart.Find(".lynx-chart__line").GetAttribute("d")!.Count(c => c == 'M'));
        Assert.Equal("M50 0h.001", chart.Find(".lynx-chart__dots").GetAttribute("d"));
        Assert.Equal("—", chart.FindAll(".lynx-chart__tip b")[2].TextContent);
    }

    [Fact]
    public void A_limit_above_every_value_is_on_the_chart()
    {
        var chart = Render<LynxChart>(p => p.Add(c => c.Items, [new("a", 10)]).Add(c => c.Limit, 100).Add(c => c.LimitText, "Slow"));

        Assert.Equal("Slow 100", chart.Find(".lynx-chart__limit").TextContent);
        Assert.Equal("--at:100%", chart.Find(".lynx-chart__limit").GetAttribute("style"));
    }

    [Fact]
    public void Many_values_have_few_labels_and_each_its_own_hint()
    {
        var chart = Chart([.. Enumerable.Range(0, 90).Select(i => (double?)i)]);

        Assert.InRange(chart.FindAll(".lynx-chart__label").Count, 5, 16);
        Assert.Equal(90, chart.FindAll(".lynx-chart__tip").Count);
    }

    [Fact]
    public void Short_labels_are_all_shown_and_the_hint_keeps_the_long_one()
    {
        var chart = Render<LynxChart>(p => p.Add(c => c.Items,
            [.. Enumerable.Range(1, 14).Select(i => new LynxChartItem($"{i} December", i) { Tick = $"{i}\nMo", Mark = i == 1 ? LynxChartMark.Now : LynxChartMark.None })]));

        Assert.Equal(14, chart.FindAll(".lynx-chart__label").Count);
        Assert.Equal("1\nMo", chart.Find("[data-mark=Now] .lynx-chart__label").TextContent);
        Assert.Contains("1 December", chart.Find(".lynx-chart__tip").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void Labels_that_would_run_into_each_other_are_thinned_out()
    {
        var chart = Render<LynxChart>(p => p.Add(c => c.Items,
            [.. Enumerable.Range(0, 24).Select(i => new LynxChartItem($"24 December, {i:00}:00", i) { Tick = $"{i:00}:00" })]));

        Assert.Equal(8, chart.FindAll(".lynx-chart__label").Count);
        Assert.Equal("03:00", chart.FindAll(".lynx-chart__label")[1].TextContent);
    }

    [Fact]
    public void Without_values_a_chart_says_so()
    {
        Assert.Empty(Chart([null, null]).FindAll("ol"));
        Assert.Equal("Quiet", Render<LynxChart>(p => p.Add(c => c.EmptyText, "Quiet")).Find("p").TextContent);
    }

    [Fact]
    public void A_small_share_is_not_said_to_be_nothing()
    {
        var shares = Render<LynxShares>(p => p.Add(s => s.Items, [new("ok", 9997), new("broken", 3, Tone: LynxTone.Danger), new("cancelled", 0)]));

        Assert.Equal([">99%", "<1%", "0%"], shares.FindAll("li span").Select(s => s.TextContent));
        Assert.Equal(2, shares.FindAll(".lynx-shares__bar i").Count);
    }

    [Fact]
    public void The_dot_of_a_small_line_stands_on_the_latest_known_value() =>
        Assert.Equal("M50 100h.001", Render<LynxSparkline>(p => p.Add(s => s.Values, [1, 2, 0, null, null])).Find(".lynx-chart__dots").GetAttribute("d"));

    [Fact]
    public void Small_charts_live_with_nothing_with_one_value_and_with_equal_ones()
    {
        Assert.Equal("", Render<LynxSparkline>(p => p.Add(s => s.Values, [])).Find(".lynx-chart__dots").GetAttribute("d"));
        Assert.Equal("M50 50h.001", Render<LynxSparkline>(p => p.Add(s => s.Values, [7])).Find(".lynx-chart__dots").GetAttribute("d"));
        Assert.Equal("M0 50L100 50", Render<LynxSparkline>(p => p.Add(s => s.Values, [7, 7])).Find(".lynx-chart__line").GetAttribute("d"));
        Assert.Equal("--at:0%", Render<LynxRanking>(p => p.Add(r => r.Items, [new("a", 0)])).Find("li").GetAttribute("style"));
        Assert.Empty(Render<LynxRanking>().FindAll("li"));
        Assert.Empty(Render<LynxShares>().FindAll("li"));
    }

    private IRenderedComponent<LynxChart> Chart(double[] values) => Chart([.. values.Select(v => (double?)v)]);

    private IRenderedComponent<LynxChart> Chart(double?[] values) =>
        Render<LynxChart>(p => p.Add(c => c.Items, [.. values.Select((v, i) => new LynxChartItem($"{i}", v))]));
}
