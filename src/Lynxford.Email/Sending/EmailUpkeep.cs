using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email;

// The two recurring jobs.
internal sealed class EmailUpkeep(EmailDatabase database, IBackgroundJobClient jobs, LynxfordEmailOptions options, TimeProvider time)
{
    // A letter whose job was lost: the app died between the save and the queue, or in the middle of an attempt. One that
    // is only waiting its turn is taken once anyway, so a second job for it does no harm.
    [JobDisplayName("Emails: find forgotten")]
    [AutomaticRetry(Attempts = 0)]
    public async Task FindForgottenAsync(CancellationToken ct)
    {
        var late = time.GetUtcNow().UtcDateTime.AddMinutes(-1);
        await using var db = await database.OpenAsync(ct);
        var forgotten = await db.Set<EmailRecord>()
            .Where(e => e.Status == EmailStatus.Queued && e.NextAttemptAt < late)
            .OrderBy(e => e.NextAttemptAt).Select(e => e.Id).Take(500).ToListAsync(ct);
        foreach (var id in forgotten)
            jobs.Enqueue<EmailDelivery>(d => d.RunAsync(id, CancellationToken.None));
    }

    [JobDisplayName("Emails: delete old")]
    public async Task DeleteOldAsync(CancellationToken ct)
    {
        var old = time.GetUtcNow().UtcDateTime - options.KeepFor;
        await using var db = await database.OpenAsync(ct);
        await db.Set<EmailRecord>().Where(e => e.QueuedAt < old && e.Status != EmailStatus.Queued).ExecuteDeleteAsync(ct);
        // Two days more: UsedAt is written once a day.
        var unused = old.AddDays(-2);
        await db.Set<EmailPicture>().Where(p => p.UsedAt < unused).ExecuteDeleteAsync(ct);
    }
}
