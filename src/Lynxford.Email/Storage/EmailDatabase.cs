using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email;

// The app's own context, without its type: only the registration knows that.
internal abstract class EmailDatabase
{
    public abstract Task<DbContext> OpenAsync(CancellationToken ct);
}
