using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications;

/// <summary>Sends notices to the users the app names, minus those who switched the kind off.</summary>
public interface INoticeSender
{
    /// <summary>
    /// Adds the notice to <paramref name="db"/>; the caller's save saves it together with the data, so there is never one without the other.
    /// Open pages learn of it once it is committed.
    /// </summary>
    /// <param name="db">The context the caller saves.</param>
    /// <param name="notice">What happened.</param>
    /// <param name="userIds">Who should know. Leave out whoever did it: they know.</param>
    /// <param name="oneForAll">
    /// True: it is one job for all of them, and the first to confirm it closes it for the rest. Somebody who must see it for themselves gets
    /// it in a call of their own.
    /// </param>
    /// <param name="ct">Cancels it.</param>
    Task SendWithSaveAsync(DbContext db, INotice notice, IReadOnlyCollection<Guid> userIds, bool oneForAll = false, CancellationToken ct = default);

    /// <summary>The same with a save of its own, when there is no data to save it with: a job that found a problem.</summary>
    /// <inheritdoc cref="SendWithSaveAsync" path="/param"/>
    Task SendAsync(INotice notice, IReadOnlyCollection<Guid> userIds, bool oneForAll = false, CancellationToken ct = default);

    /// <summary>
    /// The matter is settled: takes the unread notices with this <see cref="INotice.Key"/> away from everybody. What was read stays. Call it
    /// after the save that settled it.
    /// </summary>
    Task WithdrawAsync(string key, CancellationToken ct = default);

    /// <summary>Removes all of a user's notices in one <see cref="INotice.Scope"/>: they have left the company and may not read about it.</summary>
    Task RemoveAsync(Guid userId, string scope, CancellationToken ct = default);
}
