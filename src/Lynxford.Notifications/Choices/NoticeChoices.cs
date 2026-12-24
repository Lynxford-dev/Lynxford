using System.Resources;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications;

internal sealed class NoticeChoices(NoticeDatabase database, NoticeKinds kinds) : INoticeChoices
{
    private static readonly ResourceManager English = new("Lynxford.Notifications.Texts", typeof(NoticeChoices).Assembly);

    public async Task<NoticeSettings> GetAsync(Guid userId, CancellationToken ct)
    {
        await using var db = await database.OpenAsync(ct);
        var chosen = await db.Set<NoticeChoice>().AsNoTracking().Where(c => c.UserId == userId).ToListAsync(ct);
        return new(
            chosen.FirstOrDefault(c => c is { Kind: NoticeChoice.AllKinds, Channel: NoticeChannel.Email })?.On ?? true,
            [.. kinds.All.Select(k => k.Describe(chosen)).OrderBy(s => s.Group).ThenBy(s => s.Name)]);
    }

    public async Task<Result> SetAsync(Guid userId, string kind, NoticeChannel channel, bool enabled, CancellationToken ct)
    {
        if (kinds.All.FirstOrDefault(k => k.Name == kind)?.CanChoose(channel) != true)
            return Failure.Business(LynxfordTexts.Say(English, "Lynxford.Notifications.CannotChoose"));
        await SaveAsync(userId, kind, channel, enabled, ct);
        return Result.Ok();
    }

    public Task SetLettersAsync(Guid userId, bool enabled, CancellationToken ct) =>
        SaveAsync(userId, NoticeChoice.AllKinds, NoticeChannel.Email, enabled, ct);

    private async Task SaveAsync(Guid userId, string kind, NoticeChannel channel, bool enabled, CancellationToken ct)
    {
        await using var db = await database.OpenAsync(ct);
        if (await UpdateAsync()) return;
        db.Add(new NoticeChoice { UserId = userId, Kind = kind, Channel = channel, On = enabled });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // A second tab has just added the same row; if it was anything else, the row is still not there.
            if (!await UpdateAsync()) throw;
        }

        async Task<bool> UpdateAsync() => await db.Set<NoticeChoice>()
            .Where(c => c.UserId == userId && c.Kind == kind && c.Channel == channel)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.On, enabled), ct) > 0;
    }
}
