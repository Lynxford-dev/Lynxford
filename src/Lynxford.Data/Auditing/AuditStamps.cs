using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Lynxford.Data;

internal static class AuditStamps
{
    public static void Apply<TUserId>(DbContext context, TUserId? userId, DateTime now) where TUserId : struct
    {
        foreach (var entry in context.ChangeTracker.Entries<IAuditable<TUserId>>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    entry.Entity.CreatedBy = userId;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.UpdatedBy = userId;
                    // Marked, not only set: ExpectVersion may have marked just CreatedAt, unmarked below, and a stamp
                    // equal to the last one is no change, so no UPDATE would go out and the version go unchecked.
                    entry.Property(e => e.UpdatedAt).IsModified = true;
                    // An entity attached with Update (say, built from a form) carries no creation stamps of its own.
                    entry.Property(e => e.CreatedAt).IsModified = false;
                    entry.Property(e => e.CreatedBy).IsModified = false;
                    break;
                case EntityState.Unchanged when OwnedValueChanged(entry):
                    // An owned value has no identity of its own: changing it changes its owner. Setting through the
                    // entry marks the stamps modified; a child entity in a collection is not owned and stamps itself.
                    entry.Property(e => e.UpdatedAt).CurrentValue = now;
                    entry.Property(e => e.UpdatedBy).CurrentValue = userId;
                    break;
            }
        }
    }

    // Replacing an owned value leaves the old one Deleted and the new one Added; the new one is what the owner sees.
    // ponytail: walks from the owner, so an owned value set to null or removed from an owned collection is not seen;
    // match Deleted owned entries to their owner by key if an app needs that.
    private static bool OwnedValueChanged(EntityEntry entry) =>
        entry.Navigations
            .Where(n => n.Metadata.TargetEntityType.IsOwned())
            .SelectMany(n => n switch
            {
                ReferenceEntry r => r.TargetEntry is { } target ? [target] : [],
                CollectionEntry c => c.CurrentValue?.Cast<object>().Select(c.EntityEntry.Context.Entry) ?? [],
                _ => [],
            })
            .Any(owned => owned.State is not EntityState.Unchanged || OwnedValueChanged(owned));
}
