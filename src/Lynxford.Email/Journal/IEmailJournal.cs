namespace Lynxford.Email;

/// <summary>
/// Who got which letter, whether it went out, and what was written in it, for <see cref="LynxfordEmailOptions.KeepFor"/>. What is
/// written in a letter with a code or a link that lets somebody in is not kept: see <see cref="ILetter.KeepContent"/>.
/// </summary>
public interface IEmailJournal
{
    /// <summary>A page of letters, the newest first.</summary>
    Task<PagedList<EmailSummary>> FindAsync(EmailFilter filter, CancellationToken ct = default);

    /// <summary>One letter with its text and its attempts.</summary>
    Task<Result<EmailDetails>> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Sends the same letter once more, as a new line of the journal. Refused with <see cref="EmailFailureCodes.Expired"/>
    /// when what it says is no longer true, and with <see cref="EmailFailureCodes.NotKept"/> when that is not kept. The answer is the new letter's id.
    /// </summary>
    Task<Result<Guid>> SendAgainAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Writes down what the mail service reported later; call it from the app's webhook. False when no letter has this id:
    /// answer the service with an error, and it will report again.
    /// </summary>
    /// <param name="providerId">What <see cref="IEmailTransport.SendAsync"/> answered with.</param>
    /// <param name="delivered">True: it is in the mailbox. False: the mailbox refused it.</param>
    /// <param name="details">The service's own words.</param>
    /// <param name="ct">Cancels it.</param>
    Task<bool> ReportAsync(string? providerId, bool delivered, string? details = null, CancellationToken ct = default);
}
