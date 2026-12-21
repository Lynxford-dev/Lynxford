using EntityFramework.Exceptions.Common;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Data;

/// <summary>Saving that reports the two expected save failures as a <see cref="Result"/>.</summary>
public static class DbContextExtensions
{
    /// <summary>
    /// Saves, and turns the two failures a user can cause into a <see cref="FailureKind.Conflict"/>: someone else changed
    /// the row first (<see cref="FailureCodes.Concurrency"/>), or a unique value is already taken
    /// (<see cref="FailureCodes.Duplicate"/>). Every other save error is a bug and is thrown as before.
    /// The duplicate needs the provider's exception processor: <c>options.UseExceptionProcessor()</c> from the
    /// <c>EntityFrameworkCore.Exceptions.SqlServer</c> package (or the one for your database).
    /// </summary>
    public static async Task<Result> SaveAsync(this DbContext db, CancellationToken ct = default)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Failure.Conflict("Someone else changed this record. Reload it and try again.", FailureCodes.Concurrency);
        }
        catch (UniqueConstraintException)
        {
            return Failure.Conflict("This value is already taken.", FailureCodes.Duplicate);
        }
    }
}
