using System.Diagnostics.CodeAnalysis;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Lynxford.Email;

// The job: one attempt to deliver one letter. A mail service that is down is expected, so it is written into the journal and
// tried again by our own schedule; Hangfire's retries are for what is not expected, such as the database being away.
internal sealed partial class EmailDelivery(
    EmailDatabase database, IEmailTransport transport, EmailSeal seal, IBackgroundJobClient jobs,
    LynxfordEmailOptions options, EmailAddresses addresses, TimeProvider time, ILogger<EmailDelivery> logger)
{
    // Longer than an attempt can last, so a letter is free again only when its worker is surely dead.
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);
    private const string NoAnswerYet = "No answer was written down.";

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    [JobDisplayName("Email {0}")]
    public async Task RunAsync(Guid id, CancellationToken ct)
    {
        await using var db = await database.OpenAsync(ct);
        if (!await TakeAsync(db, id, ct)) return;
        var email = await db.Set<EmailRecord>().Include(e => e.Attempts).SingleAsync(e => e.Id == id, ct);

        if (email.ExpiresAt <= Now)
        {
            await ExpireAsync(db, email);
            return;
        }

        if (email.Attempts.Count > options.RetryDelays.Count)
        {
            await FailAsync(db, email, NoAnswerYet);
            return;
        }

        // Written before the letter goes, so an attempt whose end is lost counts too: a letter that went out and could not be
        // marked as sent would otherwise go out for ever.
        var attempt = new EmailAttempt { EmailId = id, At = Now, Error = NoAnswerYet };
        db.Add(attempt);
        // A letter queued before the redirect was set: in a copy of the production database it is meant for a real person.
        email.RedirectedTo = addresses.RedirectAllTo ?? email.RedirectedTo;
        await db.SaveChangesAsync(ct);

        var (sent, error) = await TryAsync(db, email, attempt.Id, ct);
        var now = Now;
        attempt.Error = EmailRecordText.Cut(sent?.Failure?.Message ?? error);

        // From here on nothing is cancelled: the letter may be gone already, and the journal has to know.
        if (sent is { IsSuccess: true })
        {
            (email.SentAt, email.ProviderId) = (now, EmailRecordText.Cut(sent.Value, EmailRecordText.LongestProviderId));
            email.Finish(EmailStatus.Sent);
            await db.SaveChangesAsync(CancellationToken.None);
        }
        else if (sent is null && options.RetryDelays.ElementAtOrDefault(email.Attempts.Count - 1) is var delay && delay > TimeSpan.Zero)
        {
            await TryLaterAsync(db, email, now + delay, delay);
        }
        else
        {
            await FailAsync(db, email, sent?.Failure?.Message ?? error);
        }
    }

    // One UPDATE decides who sends: a letter queued twice, or found by two servers, goes to the first of them.
    private async Task<bool> TakeAsync(DbContext db, Guid id, CancellationToken ct)
    {
        var now = Now;
        return await db.Set<EmailRecord>()
            .Where(e => e.Id == id && e.Status == EmailStatus.Queued && e.NextAttemptAt <= now)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.NextAttemptAt, now + Lease), ct) == 1;
    }

    // The service's answer, or the error that came instead of one.
    [SuppressMessage("Design", "CA1031", Justification = "Any error of the mail service means the same: write it down and try later.")]
    private async Task<(Result<string>? Sent, string? Error)> TryAsync(DbContext db, EmailRecord email, Guid attemptId, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(Timeout);
        try
        {
            return (await transport.SendAsync(await PrepareAsync(db, email, limit.Token), limit.Token), null);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // The app is stopping. Hangfire runs the job again after the restart, and the letter has to be free by then.
            await db.Set<EmailRecord>().Where(e => e.Id == email.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.NextAttemptAt, Now), CancellationToken.None);
            await db.Set<EmailAttempt>().Where(a => a.Id == attemptId).ExecuteDeleteAsync(CancellationToken.None);
            throw;
        }
        catch (Exception e)
        {
            LogAttempt(logger, e, email.Letter, email.Id);
            return (null, e is OperationCanceledException ? $"No answer in {Timeout.TotalMinutes} minutes." : $"{e.GetType().Name}: {e.Message}");
        }
    }

    private async Task<OutgoingEmail> PrepareAsync(DbContext db, EmailRecord email, CancellationToken ct)
    {
        var body = seal.OpenBody(email.Body);
        var subject = seal.Open(email.Subject);
        return new()
        {
            Id = email.Id,
            From = addresses.From,
            ReplyTo = addresses.ReplyTo,
            To = email.RedirectedTo ?? email.To,
            Subject = email.RedirectedTo is null ? subject : $"[{email.To}] {subject}",
            Html = body.Html,
            Text = body.Text,
            Pictures = await PictureStore.FindAsync(db, body.Html, ct),
        };
    }

    private async Task TryLaterAsync(DbContext db, EmailRecord email, DateTime at, TimeSpan delay)
    {
        if (email.ExpiresAt <= at)
        {
            await ExpireAsync(db, email);
            return;
        }
        email.NextAttemptAt = at;
        await db.SaveChangesAsync(CancellationToken.None);
        jobs.Schedule<EmailDelivery>(d => d.RunAsync(email.Id, CancellationToken.None), delay);
    }

    private async Task FailAsync(DbContext db, EmailRecord email, string? reason)
    {
        email.Finish(EmailStatus.Failed);
        await db.SaveChangesAsync(CancellationToken.None);
        LogFailed(logger, email.Letter, email.Id, email.Attempts.Count, reason);
    }

    private async Task ExpireAsync(DbContext db, EmailRecord email)
    {
        email.Finish(EmailStatus.Expired);
        await db.SaveChangesAsync(CancellationToken.None);
        LogExpired(logger, email.Letter, email.Id);
    }

    [LoggerMessage(LogLevel.Warning, "Letter {Letter} {EmailId} was not taken by the mail service this time.")]
    private static partial void LogAttempt(ILogger logger, Exception exception, string letter, Guid emailId);

    [LoggerMessage(LogLevel.Warning, "Letter {Letter} {EmailId} was not sent in time and no longer makes sense.")]
    private static partial void LogExpired(ILogger logger, string letter, Guid emailId);

    [LoggerMessage(LogLevel.Error, "Letter {Letter} {EmailId} is not delivered after {Attempts} attempts: {Reason}")]
    private static partial void LogFailed(ILogger logger, string letter, Guid emailId, int attempts, string? reason);
}
