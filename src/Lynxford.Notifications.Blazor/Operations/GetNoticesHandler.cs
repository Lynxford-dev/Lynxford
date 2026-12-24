using Lynxford.Data;
using Mediator;

namespace Lynxford.Notifications.Blazor;

/// <summary>Handles <see cref="GetNotices"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class GetNoticesHandler(INoticeFeed feed, ICurrentUserId<Guid> user) : IQueryHandler<GetNotices, Result<IReadOnlyList<NoticeItem>>>
{
    /// <inheritdoc />
    public async ValueTask<Result<IReadOnlyList<NoticeItem>>> Handle(GetNotices query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (await user.GetAsync(cancellationToken) is not { } id) return Nobody.SignedIn;
        return Result.Ok(await feed.GetAsync(id, query.Scope, query.UnreadOnly, Math.Clamp(query.Take, 1, 500), cancellationToken));
    }
}
