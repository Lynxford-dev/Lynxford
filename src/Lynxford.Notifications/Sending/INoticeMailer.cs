using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications;

/// <summary>
/// Turns a notice into letters. The app writes it, because only the app knows the addresses; with <c>Lynxford.Email</c> it is a loop over
/// <c>letters.SendWithSaveAsync(db, …)</c>. Register it scoped.
/// </summary>
public interface INoticeMailer
{
    /// <summary>
    /// Queues a letter to each of <paramref name="userIds"/>, who all want one. Do it in <paramref name="db"/> and do not save: the letters
    /// are saved together with the notice and the data.
    /// </summary>
    Task QueueAsync(DbContext db, INotice notice, IReadOnlyList<Guid> userIds, CancellationToken ct);
}
