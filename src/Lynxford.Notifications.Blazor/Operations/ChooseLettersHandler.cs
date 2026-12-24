using Lynxford.Data;
using Mediator;

namespace Lynxford.Notifications.Blazor;

/// <summary>Handles <see cref="ChooseLetters"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class ChooseLettersHandler(INoticeChoices choices, ICurrentUserId<Guid> user) : ICommandHandler<ChooseLetters, Result>
{
    /// <inheritdoc />
    public async ValueTask<Result> Handle(ChooseLetters command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await user.GetAsync(cancellationToken) is not { } id) return Nobody.SignedIn;
        await choices.SetLettersAsync(id, command.Enabled, cancellationToken);
        return Result.Ok();
    }
}
