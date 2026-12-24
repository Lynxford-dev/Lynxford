using System.Net.Mail;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email;

internal sealed class LetterSender(
    EmailDatabase database, LetterRenderer renderer, PictureStore pictures, EmailSeal seal, EmailAddresses addresses,
    LettersBeingSaved saving, TimeProvider time)
    : ILetterSender
{
    public Task<Result<Guid>> SendAsync(string address, ILetter letter, CancellationToken ct = default) =>
        SaveAsync(address, letter, ignoreCooldown: false, ct);

    // For the gallery: a person presses the button and looks at the result, so a cooldown would only confuse.
    public Task<Result<Guid>> SendNowAsync(string address, ILetter letter, CancellationToken ct) =>
        SaveAsync(address, letter, ignoreCooldown: true, ct);

    public Task<Result<Guid>> SendWithSaveAsync(DbContext db, string address, ILetter letter, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        return AddAsync(db, address, letter, ignoreCooldown: false, ct);
    }

    private static readonly Failure TooSoon =
        Failure.Business("This letter has just been sent. Wait a little before asking for another.", EmailFailureCodes.TooSoon);

    private async Task<Result<Guid>> SaveAsync(string address, ILetter letter, bool ignoreCooldown, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(letter);
        if (ignoreCooldown || letter.Cooldown <= TimeSpan.Zero || string.IsNullOrWhiteSpace(address))
            return await SaveNowAsync(address, letter, ignoreCooldown, ct);
        var (to, name) = (address.Trim(), $"{letter.GetType().Name}/{letter.Purpose}");
        // "Send the code again" pressed twenty times at once would otherwise find no letter yet twenty times.
        if (!saving.Begin(to, name)) return TooSoon;
        try
        {
            return await SaveNowAsync(address, letter, ignoreCooldown, ct);
        }
        finally
        {
            saving.End(to, name);
        }
    }

    private async Task<Result<Guid>> SaveNowAsync(string address, ILetter letter, bool ignoreCooldown, CancellationToken ct)
    {
        await using var db = await database.OpenAsync(ct);
        var added = await AddAsync(db, address, letter, ignoreCooldown, ct);
        if (added.IsSuccess) await db.SaveChangesAsync(ct);
        return added;
    }

    // Drawn now, not when it is sent: a mistake in the view reaches the caller, a new version of the app cannot break what
    // waits in the queue, and the journal shows exactly what went out.
    private async Task<Result<Guid>> AddAsync(DbContext db, string address, ILetter letter, bool ignoreCooldown, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(letter);
        // The address alone, without a name: "Olena <olena@example.com>" is not one.
        if (!MailAddress.TryCreate(address, out var parsed) || parsed.Address != address.Trim() || parsed.Address.Length > EmailRecordText.LongestAddress)
            return Failure.Validation("This is not an email address.", nameof(address));
        address = parsed.Address;

        var now = time.GetUtcNow().UtcDateTime;
        var name = letter.GetType().Name;
        if (!ignoreCooldown && letter.Cooldown > TimeSpan.Zero && await SentSinceAsync(db, address, name, letter.Purpose, now - letter.Cooldown, ct))
            return TooSoon;

        var drawn = await renderer.RenderAsync(letter, ct);
        await pictures.KeepAsync(drawn.Pictures, ct);
        var email = new EmailRecord
        {
            To = address,
            RedirectedTo = addresses.RedirectAllTo,
            Letter = name,
            Purpose = letter.Purpose,
            Subject = seal.Close(drawn.Subject),
            Body = seal.Close(new EmailBody(drawn.MailHtml, drawn.Text)),
            KeepContent = letter.KeepContent,
            QueuedAt = now,
            NextAttemptAt = now,
            ExpiresAt = now + letter.ValidFor,
        };
        email.DomainEvents.Add(new EmailQueued(email));
        db.Add(email);
        return email.Id;
    }

    // With SendWithSaveAsync two requests in the same instant can both pass: the save is the caller's, and so is its lock.
    private static Task<bool> SentSinceAsync(
        DbContext db, string address, string letter, string? purpose, DateTime since, CancellationToken ct) =>
        db.Set<EmailRecord>().AnyAsync(e => e.To == address && e.Letter == letter && e.Purpose == purpose && e.QueuedAt > since
            && e.Status != EmailStatus.Failed && e.Status != EmailStatus.Expired, ct);
}
