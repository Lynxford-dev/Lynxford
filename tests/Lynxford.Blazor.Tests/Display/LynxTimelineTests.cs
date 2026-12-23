using Bunit;

namespace Lynxford.Blazor.Tests.Display;

public sealed class LynxTimelineTests : BunitContext
{
    [Fact]
    public void An_event_shows_its_title_its_time_and_what_is_written_inside()
    {
        var item = Render<LynxTimelineItem>(p => p
            .Add(x => x.Title, "Sent")
            .Add(x => x.Time, "23.12.2026 17:04")
            .Add(x => x.Tone, LynxTone.Success)
            .AddChildContent("<em>to Iris</em>")).Find("li");

        Assert.Equal("Sent", item.QuerySelector("strong")!.TextContent);
        Assert.Equal("23.12.2026 17:04", item.QuerySelector(".lynx-timeline__time")!.TextContent);
        Assert.Equal("to Iris", item.QuerySelector("em")!.TextContent);
        Assert.Contains("lynx-tone--success", item.ClassList);
        Assert.False(item.HasAttribute("data-ahead"));
    }

    [Fact]
    public void An_event_still_ahead_is_marked_and_needs_neither_title_nor_time()
    {
        var item = Render<LynxTimelineItem>(p => p.Add(x => x.Ahead, true)).Find("li");

        Assert.True(item.HasAttribute("data-ahead"));
        Assert.Empty(item.Children);
    }
}
