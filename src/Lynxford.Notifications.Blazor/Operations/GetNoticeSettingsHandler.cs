using Lynxford.Data;
using Mediator;

namespace Lynxford.Notifications.Blazor;

/// <summary>Handles <see cref="GetNoticeSettings"/>. Public only because the app's generated mediator creates it.</summary>
public sealed class GetNoticeSettingsHandler(INoticeChoices choices, ICurrentUserId<Guid> user) : IQueryHandler<GetNoticeSettings, Result<NoticeSettings>>
{
    /// <inheritdoc />
    public async ValueTask<Result<NoticeSettings>> Handle(GetNoticeSettings query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (await user.GetAsync(cancellationToken) is not { } id) return Nobody.SignedIn;
        return await choices.GetAsync(id, cancellationToken);
    }
}
