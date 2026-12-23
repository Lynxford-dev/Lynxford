using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email;

/// <summary>
/// Sends letters: <c>await letters.SendAsync(user.Email, new PasswordReset(link))</c>. The letter is drawn and saved at once;
/// a background job delivers it and tries again when the mail service is down.
/// </summary>
public interface ILetterSender
{
    /// <summary>
    /// Queues a letter by itself. The answer is its id in the journal, or a failure: the address is wrong, or the same letter
    /// went there a moment ago (<see cref="ILetter.Cooldown"/>, <see cref="EmailFailureCodes.TooSoon"/>).
    /// </summary>
    Task<Result<Guid>> SendAsync(string address, ILetter letter, CancellationToken ct = default);

    /// <summary>
    /// Queues a letter together with the data it is about: it is saved by the next save of <paramref name="db"/>, and sent only
    /// if that save, and the transaction around it, succeeds.
    /// </summary>
    Task<Result<Guid>> SendWithSaveAsync(DbContext db, string address, ILetter letter, CancellationToken ct = default);
}
