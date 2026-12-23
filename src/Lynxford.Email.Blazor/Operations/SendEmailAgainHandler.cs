using Mediator;

namespace Lynxford.Email.Blazor;

/// <summary>Handles <see cref="SendEmailAgain"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class SendEmailAgainHandler(IEmailJournal journal) : ICommandHandler<SendEmailAgain, Result<Guid>>
{
    /// <inheritdoc />
    public async ValueTask<Result<Guid>> Handle(SendEmailAgain command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return await journal.SendAgainAsync(command.Id, cancellationToken);
    }
}
