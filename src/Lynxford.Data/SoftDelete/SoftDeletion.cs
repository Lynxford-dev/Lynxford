using Microsoft.EntityFrameworkCore;

namespace Lynxford.Data;

internal static class SoftDeletion
{
    public static void Apply(DbContext context, DateTime now)
    {
        foreach (var entry in context.ChangeTracker.Entries<ISoftDelete>().Where(e => e.State == EntityState.Modified))
        {
            // An entity attached with Update (say, built from a form) carries a stale DeletedAt: written back, it would
            // bring back a row deleted meanwhile. Only a real change to a loaded entity has an original that differs.
            var deletedAt = entry.Property(e => e.DeletedAt);
            if (deletedAt.IsModified && Equals(deletedAt.OriginalValue, deletedAt.CurrentValue))
                deletedAt.IsModified = false;
        }

        foreach (var entry in context.ChangeTracker.Entries<ISoftDelete>().Where(e => e.State == EntityState.Deleted))
        {
            entry.State = EntityState.Modified;
            entry.Entity.DeletedAt = now;

            // Owned types share the owner's row; left Deleted, EF would set their columns to NULL.
            foreach (var owned in entry.References)
            {
                if (owned.TargetEntry is { State: EntityState.Deleted } target && target.Metadata.IsOwned())
                    target.State = EntityState.Unchanged;
            }
        }
    }
}
