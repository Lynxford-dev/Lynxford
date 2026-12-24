namespace Lynxford.Notifications.Demo;

// Stands in for the app's chats: how many messages of clients nobody has answered.
internal sealed class Chats(LiveSignals signals)
{
    private int waiting;

    public int Waiting => waiting;

    public void Write()
    {
        Interlocked.Increment(ref waiting);
        signals.Publish(new ChatsChanged());
    }

    public void Answer()
    {
        Interlocked.Exchange(ref waiting, 0);
        signals.Publish(new ChatsChanged());
    }
}
