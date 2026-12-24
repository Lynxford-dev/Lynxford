using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications;

internal sealed class NoticeDatabase<TContext>(IDbContextFactory<TContext> factory) : NoticeDatabase where TContext : DbContext
{
    public override async Task<DbContext> OpenAsync(CancellationToken ct) => await factory.CreateDbContextAsync(ct);
}
