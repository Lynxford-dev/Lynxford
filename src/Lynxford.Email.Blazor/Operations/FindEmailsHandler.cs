using Mediator;

namespace Lynxford.Email.Blazor;

/// <summary>Handles <see cref="FindEmails"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class FindEmailsHandler(IEmailJournal journal) : IQueryHandler<FindEmails, Result<PagedList<EmailSummary>>>
{
    /// <inheritdoc />
    public async ValueTask<Result<PagedList<EmailSummary>>> Handle(FindEmails query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return await journal.FindAsync(
            new() { To = query.To, Letters = query.Letters, Statuses = query.Statuses, Skip = query.Skip, Take = query.Take }, cancellationToken);
    }
}
