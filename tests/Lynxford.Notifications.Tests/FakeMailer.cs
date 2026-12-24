using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications.Tests;

internal sealed class FakeMailer : INoticeMailer
{
    public List<(string Kind, Guid User)> Queued { get; } = [];

    public Task QueueAsync(DbContext db, INotice notice, IReadOnlyList<Guid> userIds, CancellationToken ct)
    {
        Queued.AddRange(userIds.Select(u => (notice.GetType().Name, u)));
        return Task.CompletedTask;
    }
}
