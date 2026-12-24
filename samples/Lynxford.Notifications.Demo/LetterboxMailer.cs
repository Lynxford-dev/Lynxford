using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications.Demo;

// With Lynxford.Email here stands: await letters.SendWithSaveAsync(db, address, new NoticeLetter(notice), ct);
internal sealed class LetterboxMailer(Letterbox box) : INoticeMailer
{
    public Task QueueAsync(DbContext db, INotice notice, IReadOnlyList<Guid> userIds, CancellationToken ct)
    {
        foreach (var user in userIds) box.Put($"To {Person.All.First(p => p.Id == user).Name}: {notice.Title}");
        return Task.CompletedTask;
    }
}
