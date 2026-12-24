using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Lynxford.Notifications;

/// <summary>
/// Tells the open pages that something has changed, so that they read it again. A topic is a record of the app's own:
/// <c>signals.Publish(new ChatsOf(companyId))</c>. A signal carries no data: the page asks for that itself, with its own permissions, and a
/// lost signal loses nothing. Publish after the commit, or the page reads the old state.
/// </summary>
// ponytail: inside one process. With several servers a page on another one learns of a change at its next load: then a backplane goes in here.
public sealed partial class LiveSignals(ILogger<LiveSignals> logger)
{
    private readonly Lock gate = new();
    private readonly Dictionary<object, List<Subscription>> subscriptions = [];

    /// <summary>
    /// Calls <paramref name="changed"/> after each signal on an equal topic, until disposed. It runs on the thread of whoever published, who
    /// waits for it: only start the work there. In a component use <c>LynxLive</c>.
    /// </summary>
    public IDisposable Subscribe(object topic, Action changed)
    {
        ArgumentNullException.ThrowIfNull(topic);
        ArgumentNullException.ThrowIfNull(changed);
        var subscription = new Subscription(this, topic, changed);
        lock (gate)
        {
            if (!subscriptions.TryGetValue(topic, out var same)) subscriptions[topic] = same = [];
            same.Add(subscription);
        }
        return subscription;
    }

    /// <summary>Something about <paramref name="topic"/> has changed. A page that fails does not stop the others, nor the caller.</summary>
    [SuppressMessage("Design", "CA1031", Justification = "The change is saved: whoever made it must not see the failure of somebody's page. It is logged.")]
    public void Publish(object topic)
    {
        ArgumentNullException.ThrowIfNull(topic);
        Subscription[] listening;
        lock (gate) listening = subscriptions.TryGetValue(topic, out var same) ? [.. same] : [];
        foreach (var subscription in listening)
        {
            try
            {
                subscription.Tell();
            }
            catch (Exception e)
            {
                LogFailed(logger, e, topic);
            }
        }
    }

    [LoggerMessage(LogLevel.Error, "A page listening to {Topic} failed.")]
    private static partial void LogFailed(ILogger logger, Exception exception, object topic);

    private sealed class Subscription(LiveSignals signals, object topic, Action changed) : IDisposable
    {
        // The listener's own surroundings. Those of the publisher hold the publisher's language, HTTP request and open transaction, and
        // would follow into a page of somebody else.
        private readonly ExecutionContext? own = ExecutionContext.Capture();

        public void Tell()
        {
            if (own is null) changed();
            else ExecutionContext.Run(own, static c => ((Action)c!)(), changed);
        }

        public void Dispose()
        {
            lock (signals.gate)
            {
                if (!signals.subscriptions.TryGetValue(topic, out var same)) return;
                same.Remove(this);
                if (same.Count == 0) signals.subscriptions.Remove(topic);
            }
        }
    }
}
