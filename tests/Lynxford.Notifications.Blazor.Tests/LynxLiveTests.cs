using Bunit;

namespace Lynxford.Notifications.Blazor.Tests;

public sealed class LynxLiveTests : PageTest
{
    [Fact]
    public async Task Many_signals_at_once_are_one_call_and_none_comes_after_the_page_is_closed()
    {
        var calls = 0;
        // It draws nothing, so bUnit has no render to wait for: plain delays, longer than its own.
        Render<LynxLive>(p => p.Add(l => l.Topic, new ChatsOf(1)).Add(l => l.OnChange, () => { calls++; })
            .Add(l => l.Delay, TimeSpan.FromMilliseconds(50)));

        for (var i = 0; i < 50; i++) Signals.Publish(new ChatsOf(1));
        Signals.Publish(new ChatsOf(2));
        await Task.Delay(500);
        Assert.Equal(1, calls);
        Signals.Publish(new ChatsOf(1));
        await DisposeComponentsAsync();
        Signals.Publish(new ChatsOf(1));
        await Task.Delay(200);

        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Another_topic_takes_the_place_of_the_first()
    {
        var calls = 0;
        var page = Render<LynxLive>(p => p.Add(l => l.Topic, new ChatsOf(1)).Add(l => l.OnChange, () => { calls++; }).Add(l => l.Delay, TimeSpan.Zero));

        page.Render(p => p.Add(l => l.Topic, new ChatsOf(2)));
        Signals.Publish(new ChatsOf(1));
        Signals.Publish(new ChatsOf(2));

        await Task.Delay(500);
        Assert.Equal(1, calls);
    }

    private sealed record ChatsOf(int Company);
}
