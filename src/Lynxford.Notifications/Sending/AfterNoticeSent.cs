using Lynxford.Data;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications;

// After the commit, not inside the caller's save: two saves about one matter at the same moment would delete the same rows, and the
// caller's data would be refused because of a notice. If the app stops right here, an older notice stays beside the new one.
internal sealed class AfterNoticeSent(NoticeDatabase database, LiveSignals signals) : IDomainEventHandler<NoticeSent>
{
    public async Task HandleAsync(NoticeSent domainEvent, DbContext db, CancellationToken ct)
    {
        var notice = domainEvent.Notice;
        var users = notice.Recipients.Select(r => r.UserId).ToList();
        try
        {
            if (notice.Key is not null) await KeepNewestAsync(notice.Key, users, ct);
        }
        finally
        {
            foreach (var user in users) signals.Publish(new NoticesOf(user));
        }
    }

    // The newest by number, whoever's handler this is: of two at once both come to the same answer.
    private async Task KeepNewestAsync(string key, List<Guid> users, CancellationToken ct)
    {
        await using var db = await database.OpenAsync(ct);
        var rows = db.Set<NoticeRecipient>();
        var unread = await rows.Where(r => r.Notice!.Key == key && r.ReadAt == null && users.Contains(r.UserId))
            .Select(r => new { r.UserId, r.NoticeId, r.Times, r.Notice!.Shared }).ToListAsync(ct);

        foreach (var ofUser in unread.GroupBy(r => r.UserId).Where(g => g.Count() > 1))
        {
            var newest = ofUser.MaxBy(r => r.NoticeId)!;
            var older = ofUser.Where(r => r != newest).ToList();
            var ids = older.Select(r => r.NoticeId).ToList();
            if (await rows.Where(r => r.UserId == ofUser.Key && ids.Contains(r.NoticeId)).ExecuteDeleteAsync(ct) == 0) continue;
            // One event told to somebody both in person and among others is not a repeat.
            var times = older.Where(r => r.Shared == newest.Shared).Sum(r => r.Times);
            await rows.Where(r => r.UserId == ofUser.Key && r.NoticeId == newest.NoticeId)
                .ExecuteUpdateAsync(set => set.SetProperty(r => r.Times, r => r.Times + times), ct);
        }
    }
}
