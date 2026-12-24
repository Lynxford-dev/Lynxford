using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email;

// The two recurring jobs.
internal sealed class EmailUpkeep(EmailDatabase database, IBackgroundJobClient jobs, LynxfordEmailOptions options, TimeProvider time)
{
    // A letter whose job was lost: the app died between the save and the queue, or in the middle of an attempt. One that
    // is only waiting its turn is taken once anyway, so a second job for it does no harm; one every minute would swell a queue
    // that is late as it is, so the next comes after a while.
    [JobDisplayName("Emails: find forgotten")]
    [AutomaticRetry(Attempts = 0)]
    public async Task FindForgottenAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var late = now.AddMinutes(-1);
        var before = now.AddMinutes(-10);
        await using var db = await database.OpenAsync(ct);
        var forgotten = await db.Set<EmailRecord>()
            .Where(e => e.Status == EmailStatus.Queued && e.NextAttemptAt < late && (e.FoundAt == null || e.FoundAt <= before))
            .OrderBy(e => e.NextAttemptAt).Select(e => e.Id).Take(500).ToListAsync(ct);
        await db.Set<EmailRecord>().Where(e => forgotten.Contains(e.Id)).ExecuteUpdateAsync(s => s.SetProperty(e => e.FoundAt, now), ct);
        foreach (var id in forgotten)
            jobs.Enqueue(id, options);
    }

    [JobDisplayName("Emails: delete old")]
    public async Task DeleteOldAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        if (options.KeepFor >= now - DateTime.UnixEpoch) return;   // TimeSpan.MaxValue: for ever
        var old = now - options.KeepFor;
        await using var db = await database.OpenAsync(ct);
        await db.Set<EmailRecord>().Where(e => e.QueuedAt < old && e.Status != EmailStatus.Queued).ExecuteDeleteAsync(ct);
        // Two days more: UsedAt is written once a day.
        var unused = old.AddDays(-2);
        await db.Set<EmailPicture>().Where(p => p.UsedAt < unused).ExecuteDeleteAsync(ct);
    }
}
