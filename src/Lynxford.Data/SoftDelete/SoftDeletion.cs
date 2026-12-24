using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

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
            // Only the mark is written, not the whole row: it may have been edited by someone else meanwhile, or be known here
            // by its id alone.
            entry.State = EntityState.Unchanged;
            var deletedAt = entry.Property(e => e.DeletedAt);
            deletedAt.CurrentValue = now;
            deletedAt.IsModified = true;
            KeepOwned(entry);
        }
    }

    // Owned values went Deleted together with the owner; left so, EF would clear their columns and delete their rows.
    private static void KeepOwned(EntityEntry owner)
    {
        foreach (var owned in OwnedEntries.Of(owner).ToList())
        {
            if (owned.State == EntityState.Deleted) owned.State = EntityState.Unchanged;
            KeepOwned(owned);
        }
    }
}
