namespace Lynxford.Notifications.Blazor.Tests;

// Signals as the real one does, so that a page answering itself without an end would show here.
internal sealed class FakeFeed(LiveSignals signals) : INoticeFeed
{
    private readonly List<NoticeItem> items = [];

    public List<long> Read { get; } = [];

    public int Loads { get; private set; }

    public void Add(string title, bool shared = false, string? link = null, int times = 1)
    {
        items.Insert(0, new(items.Count + 1, "Tip", title, null, link, new(2026, 1, 1, 9, 0, 0), times, shared, null, null));
        signals.Publish(new NoticesOf(Guid.Parse("11111111-1111-1111-1111-111111111111")));
    }

    public Task<IReadOnlyList<NoticeItem>> GetAsync(Guid userId, string? scope, bool unreadOnly, int take, CancellationToken ct)
    {
        Loads++;
        return Task.FromResult<IReadOnlyList<NoticeItem>>([.. items.Where(i => !unreadOnly || i.ReadAt is null).Take(take)]);
    }

    public Task<NoticeCounts> CountAsync(Guid userId, string? scope, CancellationToken ct)
    {
        var unread = items.Where(i => i.ReadAt is null).ToList();
        return Task.FromResult(new NoticeCounts(unread.Count, unread.FirstOrDefault()));
    }

    public Task ReadAsync(Guid userId, long noticeId, CancellationToken ct)
    {
        Read.Add(noticeId);
        var at = items.FindIndex(i => i.Id == noticeId);
        items[at] = items[at] with { ReadAt = DateTime.UnixEpoch, ReadBy = userId };
        signals.Publish(new NoticesOf(userId));
        return Task.CompletedTask;
    }

    public async Task ReadAllAsync(Guid userId, string? scope, CancellationToken ct)
    {
        foreach (var item in items.Where(i => i is { ReadAt: null, Shared: false }).ToList()) await ReadAsync(userId, item.Id, ct);
    }
}
