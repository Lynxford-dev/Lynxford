using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications;

// The app's own context, without its type: only the registration knows that.
internal abstract class NoticeDatabase
{
    public abstract Task<DbContext> OpenAsync(CancellationToken ct);
}
