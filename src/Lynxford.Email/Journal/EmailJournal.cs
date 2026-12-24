using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email;

internal sealed class EmailJournal(
    EmailDatabase database, LetterRegistry registry, PictureStore pictures, EmailSeal seal, EmailAddresses addresses, TimeProvider time)
    : IEmailJournal
{
    private static readonly Failure NoLetter = Failure.NotFound("There is no such letter in the journal.");

    public async Task<PagedList<EmailSummary>> FindAsync(EmailFilter filter, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        await using var db = await database.OpenAsync(ct);
        var emails = db.Set<EmailRecord>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter.To)) emails = emails.Where(e => e.To.Contains(filter.To.Trim()));
        if (filter.Letters.Count > 0) emails = emails.Where(e => filter.Letters.Contains(e.Letter));
        if (filter.Statuses.Count > 0) emails = emails.Where(e => filter.Statuses.Contains(e.Status));

        var total = await emails.CountAsync(ct);
        // Without the body: a page of letters would decrypt megabytes for nothing.
        var rows = await emails.OrderByDescending(e => e.QueuedAt).ThenBy(e => e.Id).Skip(filter.Skip).Take(filter.Take)
            .Select(e => new
            {
                e.Id, e.To, e.Letter, e.Subject, e.KeepContent, e.Status, e.QueuedAt, e.SentAt, e.NextAttemptAt, e.Report,
                Attempts = e.Attempts.Count,
                Error = e.Attempts.OrderByDescending(a => a.At).Select(a => a.Error).FirstOrDefault(),
            })
            .ToListAsync(ct);

        return new([.. rows.Select(e => Summary(e.Id, e.To, e.Letter, e.KeepContent ? e.Subject : null, e.Status, e.QueuedAt, e.SentAt, e.NextAttemptAt, e.Attempts,
            e.Report ?? e.Error))], total);
    }

    public async Task<Result<EmailDetails>> GetAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await database.OpenAsync(ct);
        if (await db.Set<EmailRecord>().AsNoTracking().Include(e => e.Attempts).SingleOrDefaultAsync(e => e.Id == id, ct) is not { } email)
            return NoLetter;

        var tries = email.Attempts.OrderBy(a => a.At).Select(a => new EmailTry(a.At, a.Error)).ToList();
        var summary = Summary(email.Id, email.To, email.Letter, email.KeepContent ? email.Subject : null, email.Status, email.QueuedAt, email.SentAt, email.NextAttemptAt,
            tries.Count, email.Report ?? tries.LastOrDefault()?.Error);
        return new EmailDetails
        {
            Summary = summary,
            Content = summary.Subject is null ? null : await ReadAsync(db, summary.Subject, email.Body, ct),
            Tries = tries,
            RedirectedTo = email.RedirectedTo,
            ExpiresAt = email.ExpiresAt,
            ProviderId = email.ProviderId,
            RepeatOf = email.RepeatOf,
        };
    }

    public async Task<Result<Guid>> SendAgainAsync(Guid id, CancellationToken ct = default)
    {
        var now = time.GetUtcNow().UtcDateTime;
        await using var db = await database.OpenAsync(ct);
        if (await db.Set<EmailRecord>().AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, ct) is not { } email)
            return NoLetter;
        if (email.Status == EmailStatus.Queued)
            return Failure.Business("This letter is still on its way.");
        if (email.ExpiresAt <= now)
            return Failure.Business("What this letter says is no longer true: its link or code has expired.", EmailFailureCodes.Expired);
        if (!email.KeepContent)
            return Failure.Business("What was written in this letter is not kept, so it cannot be sent again.", EmailFailureCodes.NotKept);

        // Its pictures live as long as the new line does, not as the first one.
        if (seal.TryOpenBody(email.Body) is not { } body)
            return Failure.Business("This letter cannot be opened any more: the key it was sealed with is gone.", EmailFailureCodes.NotKept);
        await pictures.KeepAsync(await PictureStore.FindAsync(db, body.Html, ct), ct);

        var again = new EmailRecord
        {
            To = email.To, RedirectedTo = addresses.RedirectAllTo, Letter = email.Letter, Purpose = email.Purpose, Subject = email.Subject, Body = email.Body, KeepContent = true,
            QueuedAt = now, NextAttemptAt = now, ExpiresAt = email.ExpiresAt, RepeatOf = email.Id,
        };
        again.DomainEvents.Add(new EmailQueued(again));
        db.Add(again);
        await db.SaveChangesAsync(ct);
        return again.Id;
    }

    public async Task<bool> ReportAsync(string? providerId, bool delivered, string? details = null, CancellationToken ct = default)
    {
        // Null would match every letter that has not been sent yet.
        if (string.IsNullOrEmpty(providerId)) return false;
        providerId = EmailRecordText.Cut(providerId, EmailRecordText.LongestProviderId);
        var status = delivered ? EmailStatus.Delivered : EmailStatus.Bounced;
        details = EmailRecordText.Cut(details);
        await using var db = await database.OpenAsync(ct);
        // The reports come in any order: a letter that came back stays so, and its reason too.
        var letters = db.Set<EmailRecord>().Where(e => e.ProviderId == providerId);
        return await letters.Where(e => !delivered || e.Status != EmailStatus.Bounced)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Status, status).SetProperty(e => e.Report, details), ct) > 0
            || await letters.AnyAsync(ct);
    }

    private async Task<RenderedLetter> ReadAsync(DbContext db, string subject, byte[] sealedBody, CancellationToken ct)
    {
        var body = seal.OpenBody(sealedBody);
        return new(subject, body.Html, body.Text, await PictureStore.FindAsync(db, body.Html, ct));
    }

    private EmailSummary Summary(Guid id, string to, string letter, byte[]? subject, EmailStatus status, DateTime queuedAt, DateTime? sentAt,
        DateTime nextAttemptAt, int attempts, string? problem) => new()
        {
            Id = id,
            To = to,
            Letter = letter,
            // A letter removed from the app since then keeps its key for a name.
            LetterName = registry.All.FirstOrDefault(l => l.Key == letter)?.Name ?? letter,
            Subject = subject is null ? null : seal.TryOpen(subject),
            KeepContent = subject is not null,
            Status = status,
            QueuedAt = queuedAt,
            SentAt = sentAt,
            NextAttemptAt = status == EmailStatus.Queued ? nextAttemptAt : null,
            Attempts = attempts,
            Problem = problem,
        };
}
