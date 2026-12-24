using Microsoft.Extensions.Logging.Abstractions;

namespace Lynxford.Notifications.Tests;

public sealed class LiveSignalsTests
{
    private readonly LiveSignals signals = new(NullLogger<LiveSignals>.Instance);

    [Fact]
    public void Only_those_who_listen_to_an_equal_topic_are_told_until_they_leave()
    {
        var told = new List<string>();
        using var one = signals.Subscribe(new ChatsOf(1), () => told.Add("one"));
        using var two = signals.Subscribe(new ChatsOf(2), () => told.Add("two"));

        signals.Publish(new ChatsOf(1));
        one.Dispose();
        signals.Publish(new ChatsOf(1));

        Assert.Equal(["one"], told);
    }

    [Fact]
    public void A_page_that_fails_stops_neither_the_others_nor_the_caller()
    {
        var told = false;
        using var broken = signals.Subscribe(new ChatsOf(1), () => throw new InvalidOperationException());
        using var well = signals.Subscribe(new ChatsOf(1), () => told = true);

        signals.Publish(new ChatsOf(1));

        Assert.True(told);
    }

    [Fact]
    public void Nothing_of_the_publisher_follows_into_the_page_of_another_user()
    {
        var user = new AsyncLocal<string>();
        string? seen = null;
        user.Value = "listener";
        using var listening = signals.Subscribe(new ChatsOf(1), () => seen = user.Value);

        user.Value = "publisher";
        signals.Publish(new ChatsOf(1));

        Assert.Equal("listener", seen);
    }

    private sealed record ChatsOf(int Company);
}
