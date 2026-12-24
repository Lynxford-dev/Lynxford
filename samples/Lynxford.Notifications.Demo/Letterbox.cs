namespace Lynxford.Notifications.Demo;

// Where the letters of the demo end up.
internal sealed class Letterbox
{
    private readonly Lock gate = new();
    private readonly List<string> letters = [];

    public IReadOnlyList<string> Letters
    {
        get
        {
            lock (gate) return [.. letters];
        }
    }

    public void Put(string letter)
    {
        lock (gate) letters.Insert(0, letter);
    }
}
