using Lynxford.Data;
using Mediator;

namespace Lynxford.Notifications.Blazor;

/// <summary>Handles <see cref="CountNotices"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class CountNoticesHandler(INoticeFeed feed, ICurrentUserId<Guid> user) : IQueryHandler<CountNotices, Result<NoticeCounts>>
{
    /// <inheritdoc />
    public async ValueTask<Result<NoticeCounts>> Handle(CountNotices query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (await user.GetAsync(cancellationToken) is not { } id) return Nobody.SignedIn;
        return await feed.CountAsync(id, query.Scope, cancellationToken);
    }
}
