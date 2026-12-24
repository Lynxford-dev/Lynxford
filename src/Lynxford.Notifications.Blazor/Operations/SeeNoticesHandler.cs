using Lynxford.Data;
using Mediator;

namespace Lynxford.Notifications.Blazor;

/// <summary>Handles <see cref="SeeNotices"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class SeeNoticesHandler(INoticeFeed feed, ICurrentUserId<Guid> user) : ICommandHandler<SeeNotices, Result>
{
    /// <inheritdoc />
    public async ValueTask<Result> Handle(SeeNotices command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await user.GetAsync(cancellationToken) is not { } id) return Nobody.SignedIn;
        await feed.SeeAsync(id, command.Scope, cancellationToken);
        return Result.Ok();
    }
}
