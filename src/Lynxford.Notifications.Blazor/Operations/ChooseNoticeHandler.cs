using Lynxford.Data;
using Mediator;

namespace Lynxford.Notifications.Blazor;

/// <summary>Handles <see cref="ChooseNotice"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class ChooseNoticeHandler(INoticeChoices choices, ICurrentUserId<Guid> user) : ICommandHandler<ChooseNotice, Result>
{
    /// <inheritdoc />
    public async ValueTask<Result> Handle(ChooseNotice command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await user.GetAsync(cancellationToken) is not { } id) return Nobody.SignedIn;
        return await choices.SetAsync(id, command.Kind, command.Channel, command.Enabled, cancellationToken);
    }
}
