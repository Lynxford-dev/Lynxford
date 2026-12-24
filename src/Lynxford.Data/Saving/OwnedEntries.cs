using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Lynxford.Data;

internal static class OwnedEntries
{
    // The owned values an entity has now, one level down: single ones and those in collections.
    public static IEnumerable<EntityEntry> Of(EntityEntry owner) =>
        owner.Navigations
            .Where(n => n.Metadata.TargetEntityType.IsOwned())
            .SelectMany(n => n switch
            {
                ReferenceEntry r => r.TargetEntry is { } target ? [target] : [],
                CollectionEntry c => c.CurrentValue?.Cast<object>().Select(c.FindEntry).OfType<EntityEntry>() ?? [],
                _ => Enumerable.Empty<EntityEntry>(),
            });
}
