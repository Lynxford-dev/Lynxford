using Lynxford.Data;
using Mediator;

namespace Lynxford.Notifications.Blazor;

/// <summary>Handles <see cref="ReadNotice"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class ReadNoticeHandler(INoticeFeed feed, ICurrentUserId<Guid> user) : ICommandHandler<ReadNotice, Result>
{
    /// <inheritdoc />
    public async ValueTask<Result> Handle(ReadNotice command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (await user.GetAsync(cancellationToken) is not { } id) return Nobody.SignedIn;
        await feed.ReadAsync(id, command.Id, cancellationToken);
        return Result.Ok();
    }
}
