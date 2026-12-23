using Mediator;

namespace Lynxford.Email.Blazor;

/// <summary>Handles <see cref="SendSample"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class SendSampleHandler(ILetterCatalog letters) : ICommandHandler<SendSample, Result<Guid>>
{
    /// <inheritdoc />
    public async ValueTask<Result<Guid>> Handle(SendSample command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        return await letters.SendSampleAsync(command.Key, command.Sample, command.Address, cancellationToken);
    }
}
