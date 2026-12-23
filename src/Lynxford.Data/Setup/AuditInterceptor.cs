using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Lynxford.Data;

// Runs before every save: turns removals of ISoftDelete entities into soft deletes, then stamps IAuditable ones.
internal sealed class AuditInterceptor<TUserId>(ICurrentUserId<TUserId> currentUser, TimeProvider time)
    : SaveChangesInterceptor where TUserId : struct
{
    // The current user is read asynchronously, so saving is SaveChangesAsync only.
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result) =>
        throw new NotSupportedException("Lynxford.Data reads the current user asynchronously: use SaveChangesAsync.");

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not { } context) return result;

        var now = time.GetUtcNow().UtcDateTime;

        context.ChangeTracker.DetectChanges();
        RefuseOtherUserIdTypes(context);
        // Asked only when there is somewhere to write the answer: a background job may have nobody to ask.
        var userId = context.ChangeTracker.Entries<IAuditable<TUserId>>().Any() ? await currentUser.GetAsync(cancellationToken) : null;

        // Soft delete first: it turns a removal into a change, which the stamps then record as an update.
        SoftDeletion.Apply(context, now);
        AuditStamps.Apply(context, userId, now);

        return result;
    }

    // UseLynxford<Guid> with an IAuditable<int> entity would leave its stamps empty without a word.
    private static void RefuseOtherUserIdTypes(DbContext context)
    {
        var other = context.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified)
            .SelectMany(e => e.Entity.GetType().GetInterfaces())
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IAuditable<>) &&
                                 i.GetGenericArguments()[0] != typeof(TUserId));
        if (other is not null)
            throw new InvalidOperationException(
                $"An entity is {other.Name}<{other.GetGenericArguments()[0].Name}>, but the context was set up with " +
                $"UseLynxford<{typeof(TUserId).Name}>: use one user id type for both.");
    }
}
