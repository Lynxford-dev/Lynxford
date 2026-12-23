using System.Text.RegularExpressions;
using Lynxford.Data;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email;

internal sealed partial class PictureStore(EmailDatabase database, TimeProvider time)
{
    // In a context of its own: two letters with a new logo may save it at the same moment, and the loser must not lose the
    // caller's data with it. A picture whose letter was never saved goes with the next clean-up.
    public async Task KeepAsync(IReadOnlyList<LetterPicture> pictures, CancellationToken ct)
    {
        if (pictures.Count == 0) return;
        var now = time.GetUtcNow().UtcDateTime;
        await using var db = await database.OpenAsync(ct);
        var ids = pictures.Select(p => p.Id).ToList();
        // First marked, then looked for: one that the clean-up took a moment before is stored again. Once a day is enough.
        await db.Set<EmailPicture>().Where(p => ids.Contains(p.Id) && p.UsedAt < now.AddDays(-1))
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.UsedAt, now), ct);
        var stored = await db.Set<EmailPicture>().Where(p => ids.Contains(p.Id)).Select(p => p.Id).ToListAsync(ct);

        foreach (var picture in pictures.Where(p => !stored.Contains(p.Id)))
        {
            var added = db.Add(new EmailPicture { Id = picture.Id, Content = picture.Content.ToArray(), ContentType = picture.ContentType, UsedAt = now });
            var saved = await db.SaveAsync(ct);
            if (!saved.IsSuccess && saved.Failure.Code != FailureCodes.Duplicate)
                throw new InvalidOperationException($"A picture of a letter was not saved: {saved.Failure.Message}");
            added.State = EntityState.Detached;
        }
    }

    public static async Task<IReadOnlyList<LetterPicture>> FindAsync(DbContext db, string html, CancellationToken ct)
    {
        var ids = Cid().Matches(html).Select(m => m.Groups[1].Value).Distinct().ToList();
        if (ids.Count == 0) return [];
        var found = await db.Set<EmailPicture>().AsNoTracking().Where(p => ids.Contains(p.Id)).ToListAsync(ct);
        return [.. found.Select(p => new LetterPicture(p.Content, p.ContentType))];
    }

    [GeneratedRegex("cid:([0-9a-f]{64})")]
    private static partial Regex Cid();
}
