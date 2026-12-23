using Mediator;

namespace Lynxford.Email.Blazor;

/// <summary>Handles <see cref="GetEmail"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class GetEmailHandler(IEmailJournal journal) : IQueryHandler<GetEmail, Result<EmailDetails>>
{
    /// <inheritdoc />
    public async ValueTask<Result<EmailDetails>> Handle(GetEmail query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return await journal.GetAsync(query.Id, cancellationToken);
    }
}
