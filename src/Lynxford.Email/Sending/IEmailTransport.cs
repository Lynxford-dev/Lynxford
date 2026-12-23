namespace Lynxford.Email;

/// <summary>
/// Hands a letter to the mail service: Azure, SMTP, anything. The app implements it and registers it:
/// <c>services.AddTransient&lt;IEmailTransport, AzureTransport&gt;()</c>.
/// </summary>
public interface IEmailTransport
{
    /// <summary>
    /// Answers with the service's own id of the letter, by which a later report finds it
    /// (<see cref="IEmailJournal.ReportAsync"/>), or with a failure when the service will never take this letter: no such
    /// address. Let every exception out: the service is down, and the letter is tried again later.
    /// </summary>
    Task<Result<string>> SendAsync(OutgoingEmail email, CancellationToken ct);
}
