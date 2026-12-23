namespace Lynxford.Email.Blazor.Tests;

internal sealed class FakeJournal : IEmailJournal
{
    private static readonly DateTime Noon = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);

    public List<EmailDetails> Emails { get; } = [];

    public List<EmailFilter> Asked { get; } = [];

    public List<Guid> SentAgain { get; } = [];

    public EmailDetails Add(EmailStatus status, DateTime? next = null, bool readable = true, bool kept = true, params string?[] tries)
    {
        var email = new EmailDetails
        {
            Summary = new()
            {
                Id = Guid.NewGuid(), To = "ann@example.com", Letter = "Bill", LetterName = "The bill", Subject = kept ? "Your bill" : null, KeepContent = kept, Status = status,
                QueuedAt = Noon, SentAt = null, NextAttemptAt = next, Attempts = tries.Length, Problem = tries.LastOrDefault(),
            },
            Content = readable && kept ? FakeCatalog.Letter("Your bill") : null,
            Tries = [.. tries.Select((error, i) => new EmailTry(Noon.AddMinutes(i), error))],
            RedirectedTo = null, ExpiresAt = null, ProviderId = null, RepeatOf = null,
        };
        Emails.Add(email);
        return email;
    }

    public Task<PagedList<EmailSummary>> FindAsync(EmailFilter filter, CancellationToken ct = default)
    {
        Asked.Add(filter);
        return Task.FromResult(new PagedList<EmailSummary>([.. Emails.Select(e => e.Summary)], Emails.Count));
    }

    public Task<Result<EmailDetails>> GetAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(Result.Ok(Emails.Single(e => e.Summary.Id == id)));

    public Task<Result<Guid>> SendAgainAsync(Guid id, CancellationToken ct = default)
    {
        SentAgain.Add(id);
        return Task.FromResult(Result.Ok(Guid.NewGuid()));
    }

    public Task<bool> ReportAsync(string? providerId, bool delivered, string? details = null, CancellationToken ct = default) =>
        throw new NotSupportedException();
}
