using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Data;

/// <summary>Model conventions for the Lynxford interfaces.</summary>
public static class ModelBuilderExtensions
{
    /// <summary>
    /// Hides soft-deleted rows of every <see cref="ISoftDelete"/> entity and keeps the raised events of every
    /// <see cref="IHasDomainEvents"/> entity out of the model. Call it last in <c>OnModelCreating</c>, after
    /// every entity is configured.
    /// </summary>
    public static ModelBuilder ApplyLynxfordConventions(this ModelBuilder modelBuilder)
    {
        var softDeleted = modelBuilder.Model.GetEntityTypes()
            .Where(t => typeof(ISoftDelete).IsAssignableFrom(t.ClrType)).ToList();

        // A filter belongs on the root of an inheritance tree, and owned types cannot have one: such an entity would be
        // soft-deleted on save, yet its deleted rows would keep coming back from queries.
        var unfiltered = softDeleted
            .Where(t => t.IsOwned() || !typeof(ISoftDelete).IsAssignableFrom(t.GetRootType().ClrType))
            .Select(t => t.ClrType.Name).ToList();
        if (unfiltered.Count > 0)
            throw new InvalidOperationException(
                $"{string.Join(", ", unfiltered)}: ISoftDelete must be on the root of the inheritance tree, and an owned " +
                "type cannot be ISoftDelete — its deleted rows could not be hidden from queries.");

        foreach (var entityType in softDeleted.Where(t => t.BaseType is null))
            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(ISoftDelete.FilterName, NotDeleted(entityType.ClrType));

        // Raised events live only until the save: not a column, not a relationship. Ignored where the type first has them.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(t => typeof(IHasDomainEvents).IsAssignableFrom(t.ClrType)
                                 && !typeof(IHasDomainEvents).IsAssignableFrom(t.BaseType?.ClrType)).ToList())
            modelBuilder.Entity(entityType.ClrType).Ignore(nameof(IHasDomainEvents.DomainEvents));

        return modelBuilder;
    }

    // e => e.DeletedAt == null, for a type known only at run time.
    private static LambdaExpression NotDeleted(Type clrType)
    {
        var entity = Expression.Parameter(clrType, "e");
        var deletedAt = Expression.Property(entity, nameof(ISoftDelete.DeletedAt));
        return Expression.Lambda(Expression.Equal(deletedAt, Expression.Constant(null, typeof(DateTime?))), entity);
    }
}
