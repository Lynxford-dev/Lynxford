using Bunit;
using Lynxford.Blazor;

namespace Lynxford.Notifications.Blazor.Tests;

public sealed class LynxNoticeBellTests : PageTest
{
    [Fact]
    public async Task A_new_notice_changes_the_number_by_itself_and_is_shown_in_the_corner()
    {
        Feed.Add("Old");
        var host = Render<LynxHost>();
        var bell = Render<LynxNoticeBell>();
        Assert.Equal("1", bell.Find(".lynx-bell__count").TextContent);
        Assert.DoesNotContain("Old", host.Markup, StringComparison.Ordinal);

        Feed.Add("Just now");

        await bell.WaitForAssertionAsync(() => Assert.Equal("2", bell.Find(".lynx-bell__count").TextContent));
        await host.WaitForAssertionAsync(() => Assert.Contains("Just now", host.Markup, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Opening_it_clears_the_number_and_leaves_a_dot_for_what_is_unread()
    {
        Feed.Add("The key does not work");
        var host = Render<LynxHost>();
        var bell = Render<LynxNoticeBell>();

        await bell.Find("button").ClickAsync(new());

        await host.WaitForAssertionAsync(() => Assert.Contains("The key does not work", host.Markup, StringComparison.Ordinal));
        await bell.WaitForAssertionAsync(() => Assert.NotNull(bell.Find(".lynx-bell__dot")));
        Assert.Empty(bell.FindAll(".lynx-bell__count"));
    }

    [Fact]
    public async Task An_open_list_does_not_go_on_loading_itself()
    {
        Feed.Add("One");
        Render<LynxNoticeList>();

        // Three times as long as one round takes.
        await Task.Delay(1000);

        Assert.InRange(Feed.Loads, 1, 2);
    }

    [Fact]
    public async Task A_click_on_a_link_reads_a_notice_of_ones_own_but_never_closes_a_shared_one()
    {
        Feed.Add("Mine", link: "/clients/1");
        Feed.Add("Ours", shared: true, link: "/clients/2");
        var list = Render<LynxNoticeList>();

        await list.FindAll("a")[0].ClickAsync(new());
        await list.FindAll("a")[1].ClickAsync(new());
        Assert.Equal([1], Feed.Read);

        await list.FindAll("button").Single(b => b.TextContent.Trim() == "Got it").ClickAsync(new());
        Assert.Equal([1, 2], Feed.Read);
    }

    [Fact]
    public async Task Older_ones_come_on_request()
    {
        for (var i = 0; i < 25; i++) Feed.Add($"Notice {i}");
        var list = Render<LynxNoticeList>();
        Assert.Equal(20, list.FindAll("li").Count);

        await list.FindAll("button").Single(b => b.TextContent.Trim() == "Show more").ClickAsync(new());

        await list.WaitForAssertionAsync(() => Assert.Equal(25, list.FindAll("li").Count));
    }
}
