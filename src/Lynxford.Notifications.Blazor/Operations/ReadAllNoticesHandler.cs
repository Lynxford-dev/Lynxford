using Lynxford.Data;
using Mediator;

namespace Lynxford.Notifications.Blazor;

/// <summary>Handles <see cref="ReadAllNotices"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class ReadAllNoticesHandler(INoticeFeed feed, ICurrentUserId<Guid> user) : ICommandHandler<ReadAllNotices, Result>
{
    /// <inheritdoc />
    public async ValueTask<Result> Handle(ReadAllNotices command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await user.GetAsync(cancellationToken) is not { } id) return Nobody.SignedIn;
        await feed.ReadAllAsync(id, command.Scope, cancellationToken);
        return Result.Ok();
    }
}
