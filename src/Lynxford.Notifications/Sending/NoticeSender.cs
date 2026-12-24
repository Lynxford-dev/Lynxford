using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications;

internal sealed class NoticeSender(
    NoticeDatabase database, NoticeKinds kinds, LiveSignals signals, TimeProvider time, IEnumerable<INoticeMailer> mailers) : INoticeSender
{
    public async Task SendWithSaveAsync(DbContext db, INotice notice, IReadOnlyCollection<Guid> userIds, bool oneForAll, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(notice);
        ArgumentNullException.ThrowIfNull(userIds);

        var kind = kinds.Of(notice.GetType());
        var record = NoticeRecord.From(kind.Name, notice, oneForAll, time.GetUtcNow().UtcDateTime);
        var users = userIds.Distinct().ToList();
        var chosen = (await db.Set<NoticeChoice>().AsNoTracking()
            .Where(c => users.Contains(c.UserId) && (c.Kind == kind.Name || c.Kind == NoticeChoice.AllKinds)).ToListAsync(ct))
            .ToLookup(c => c.UserId);

        foreach (var user in users.Where(u => kind.IsShownTo(chosen[u])))
            record.Recipients.Add(new() { UserId = user });
        if (record.Recipients.Count > 0)
        {
            record.DomainEvents.Add(new NoticeSent(record));
            db.Add(record);
        }

        var byLetter = users.Where(u => kind.IsMailedTo(chosen[u])).ToList();
        if (byLetter.Count == 0) return;
        foreach (var mailer in mailers)
            await mailer.QueueAsync(db, notice, byLetter, ct);
    }

    public async Task SendAsync(INotice notice, IReadOnlyCollection<Guid> userIds, bool oneForAll, CancellationToken ct)
    {
        await using var db = await database.OpenAsync(ct);
        await SendWithSaveAsync(db, notice, userIds, oneForAll, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task WithdrawAsync(string key, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        await using var db = await database.OpenAsync(ct);
        await RemoveAsync(db.Set<NoticeRecipient>().Where(r => r.Notice!.Key == key && r.ReadAt == null), ct);
    }

    public async Task RemoveAsync(Guid userId, string scope, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);
        await using var db = await database.OpenAsync(ct);
        await RemoveAsync(db.Set<NoticeRecipient>().Where(r => r.UserId == userId && r.Notice!.Scope == scope), ct);
    }

    private async Task RemoveAsync(IQueryable<NoticeRecipient> rows, CancellationToken ct)
    {
        var users = await rows.Select(r => r.UserId).Distinct().ToListAsync(ct);
        if (users.Count == 0) return;
        await rows.ExecuteDeleteAsync(ct);
        foreach (var user in users) signals.Publish(new NoticesOf(user));
    }
}
