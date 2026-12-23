using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email;

internal sealed class EmailDatabase<TContext>(IDbContextFactory<TContext> factory) : EmailDatabase where TContext : DbContext
{
    public override async Task<DbContext> OpenAsync(CancellationToken ct) => await factory.CreateDbContextAsync(ct);
}
