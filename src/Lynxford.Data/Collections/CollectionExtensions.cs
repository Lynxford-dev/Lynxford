namespace Lynxford.Data;

/// <summary>Helpers for an entity's child collections.</summary>
public static class CollectionExtensions
{
    /// <summary>
    /// Makes <paramref name="entities"/> match <paramref name="items"/> by key: removes entities with no matching item,
    /// updates the ones that match, creates one for every item without a match (a new item's key is usually empty).
    /// A removed child is deleted on save — softly, when it is <see cref="ISoftDelete"/> — if its link to the parent is
    /// required. With an optional link EF only clears the child's foreign key and the row stays.
    /// </summary>
    public static void SyncWith<TEntity, TItem, TKey>(
        this ICollection<TEntity> entities,
        IEnumerable<TItem> items,
        Func<TEntity, TKey> entityKey,
        Func<TItem, TKey> itemKey,
        Func<TItem, TEntity> create,
        Action<TEntity, TItem> update)
        where TKey : notnull
    {
        var incoming = items.ToList();
        var incomingKeys = incoming.Select(itemKey).ToHashSet();

        // A child added by an earlier sync and not saved yet still has an empty key; its item creates it again below.
        foreach (var gone in entities.Where(e => IsEmpty(entityKey(e)) || !incomingKeys.Contains(entityKey(e))).ToList())
            entities.Remove(gone);

        var existing = entities.ToDictionary(entityKey);
        foreach (var item in incoming)
        {
            if (existing.TryGetValue(itemKey(item), out var entity))
                update(entity, item);
            else
                entities.Add(create(item));
        }
    }

    private static bool IsEmpty<TKey>(TKey key) => EqualityComparer<TKey>.Default.Equals(key, default);
}
