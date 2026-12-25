using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications;

internal sealed class NoticeFeed(NoticeDatabase database, LiveSignals signals, TimeProvider time) : INoticeFeed
{
    private static readonly Expression<Func<NoticeRecipient, NoticeItem>> Item = r => new NoticeItem(
        r.NoticeId, r.Notice!.Kind, r.Notice.Title, r.Notice.Text, r.Notice.Link, r.Notice.SentAt, r.Times, r.Notice.Shared, r.ReadAt, r.ReadBy);

    public async Task<IReadOnlyList<NoticeItem>> GetAsync(Guid userId, string? scope, bool unreadOnly, int take, CancellationToken ct)
    {
        await using var db = await database.OpenAsync(ct);
        var rows = Of(db, userId, scope);
        if (unreadOnly) rows = rows.Where(r => r.ReadAt == null);
        return await rows.OrderByDescending(r => r.NoticeId).Take(take).Select(Item).ToListAsync(ct);
    }

    public async Task<NoticeCounts> CountAsync(Guid userId, string? scope, CancellationToken ct)
    {
        await using var db = await database.OpenAsync(ct);
        var unread = Of(db, userId, scope).Where(r => r.ReadAt == null);
        return new(
            await unread.CountAsync(ct),
            await unread.OrderByDescending(r => r.NoticeId).Select(Item).FirstOrDefaultAsync(ct));
    }

    public async Task ReadAsync(Guid userId, long noticeId, CancellationToken ct)
    {
        await using var db = await database.OpenAsync(ct);
        var all = db.Set<NoticeRecipient>().Where(r => r.NoticeId == noticeId);
        // Asked by the user's own row: the number of a notice comes from the browser.
        var shared = await all.Where(r => r.UserId == userId).Select(r => (bool?)r.Notice!.Shared).FirstOrDefaultAsync(ct);
        if (shared is null) return;
        await ReadAsync(shared.Value ? all : all.Where(r => r.UserId == userId), userId, ct);
    }

    public async Task ReadAllAsync(Guid userId, string? scope, CancellationToken ct)
    {
        await using var db = await database.OpenAsync(ct);
        await ReadAsync(Of(db, userId, scope).Where(r => !r.Notice!.Shared), userId, ct);
    }

    private async Task ReadAsync(IQueryable<NoticeRecipient> rows, Guid reader, CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var users = await rows.Where(r => r.ReadAt == null).Select(r => r.UserId).Distinct().ToListAsync(ct);
        // Of two who confirm at once the first stays the reader.
        await rows.Where(r => r.ReadAt == null).ExecuteUpdateAsync(set => set
            .SetProperty(r => r.ReadAt, now).SetProperty(r => r.ReadBy, reader), ct);
        foreach (var user in users) signals.Publish(new NoticesOf(user));
    }

    private static IQueryable<NoticeRecipient> Of(DbContext db, Guid userId, string? scope)
    {
        var rows = db.Set<NoticeRecipient>().Where(r => r.UserId == userId);
        return scope is null ? rows : rows.Where(r => r.Notice!.Scope == null || r.Notice.Scope == scope);
    }
}
