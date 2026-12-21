using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Data;

/// <summary>Small pieces for the queries an entity's <c>*Queries</c> class and a filter's <c>Apply</c> are made of.</summary>
public static class QueryableExtensions
{
    /// <summary>
    /// Adds <paramref name="predicate"/> only when <paramref name="condition"/> holds, so a filter reads as one chain:
    /// <c>.WhereIf(filter.Keyword is not null, c => c.CodeHash == hash)</c>.
    /// </summary>
    public static IQueryable<T> WhereIf<T>(this IQueryable<T> query, bool condition, Expression<Func<T, bool>> predicate) =>
        condition ? query.Where(predicate) : query;

    /// <summary>
    /// The first row matching <paramref name="predicate"/>, or a <see cref="FailureKind.NotFound"/> failure with
    /// <paramref name="message"/>. The row is tracked by the query's own context, so the caller can change and save it.
    /// </summary>
    public static async Task<Result<T>> FirstOrNotFoundAsync<T>(
        this IQueryable<T> query, Expression<Func<T, bool>> predicate, string message, CancellationToken ct = default)
        where T : class
    {
        var found = await query.FirstOrDefaultAsync(predicate, ct);
        return found is null ? Failure.NotFound(message) : Result.Ok(found);
    }

    /// <summary>
    /// The entity with key <paramref name="id"/>, or a <see cref="FailureKind.NotFound"/> failure with
    /// <paramref name="message"/>. Works on any query, so the <c>Include</c>s and access filters before it apply:
    /// <c>db.Clients.ForEdit().VisibleTo(caller).FindOrNotFoundAsync(id, "Client not found.", ct)</c>.
    /// </summary>
    public static Task<Result<T>> FindOrNotFoundAsync<T, TId>(
        this IQueryable<T> query, TId id, string message, CancellationToken ct = default)
        where T : class, IEntity<TId>
        where TId : notnull
    {
        // e => e.Id == id, with id read from an object so EF sends it as a parameter, not one cached query per value.
        var entity = Expression.Parameter(typeof(T), "e");
        var key = Expression.Property(Expression.Constant(new Key<TId>(id)), nameof(Key<TId>.Value));
        var matches = Expression.Lambda<Func<T, bool>>(Expression.Equal(Expression.Property(entity, nameof(IEntity<TId>.Id)), key), entity);
        return query.FirstOrNotFoundAsync(matches, message, ct);
    }

    private sealed class Key<TId>(TId value)
    {
        public TId Value { get; } = value;
    }
}
