using EntityFramework.Exceptions.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Lynxford.Data;

/// <summary>Saving that reports the two expected save failures as a <see cref="Result"/>.</summary>
public static class DbContextExtensions
{
    /// <summary>
    /// Saves, and turns the two failures a user can cause into a <see cref="FailureKind.Conflict"/>: someone else changed
    /// the row first (<see cref="FailureCodes.Concurrency"/>), or a unique value is already taken
    /// (<see cref="FailureCodes.Duplicate"/>, or the index's own <c>HasDuplicateMessage</c>). Every other save error is a
    /// bug and is thrown as before.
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
        catch (UniqueConstraintException ex)
        {
            if (IndexBuilderExtensions.DuplicateMessageOf(ex) is { } message)
                return Failure.Conflict(message);
            return Failure.Conflict("This value is already taken.", FailureCodes.Duplicate);
        }
    }

    /// <summary>
    /// Makes the next save of <paramref name="entity"/> fail with <see cref="FailureCodes.Concurrency"/> unless the row
    /// still has <paramref name="version"/> — the version the form was loaded with — so an edit made by someone else
    /// while the form was open is not overwritten. Call it on the loaded entity before changing it.
    /// The save always updates the entity's own row, even when only rows of its collections change: the version is checked,
    /// and the row gets a new one, so the entity's version covers everything edited through it.
    /// </summary>
    public static void ExpectVersion<T>(this DbContext db, T entity, byte[] version) where T : class, IVersioned
    {
        ArgumentNullException.ThrowIfNull(version);
        var entry = db.Entry(entity);
        var rowVersion = entry.Property(nameof(IVersioned.RowVersion));
        rowVersion.OriginalValue = version;

        // EF checks the version in the row's UPDATE, and sends none for a row with nothing changed. One column written
        // with its own value is enough; it must be in the table that holds the version. Not DeletedAt: SoftDeletion takes
        // back a mark on it without a change.
        var touched = rowVersion.Metadata.DeclaringType.GetProperties()
            .First(p => p.GetAfterSaveBehavior() == PropertySaveBehavior.Save
                && !(entity is ISoftDelete && p.Name == nameof(ISoftDelete.DeletedAt)));
        entry.Property(touched).IsModified = true;
    }
}
