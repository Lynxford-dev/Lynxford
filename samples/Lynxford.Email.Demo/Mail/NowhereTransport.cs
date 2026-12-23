namespace Lynxford.Email.Demo.Mail;

// Takes every letter and keeps none, as long as the switch on the page lets it.
internal sealed class NowhereTransport(MailServiceSwitch mail) : IEmailTransport
{
    public Task<Result<string>> SendAsync(OutgoingEmail email, CancellationToken ct)
    {
        if (mail.IsDown) throw new HttpRequestException("503 Service Unavailable");
        if (email.To.StartsWith("nobody@", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(Result.Fail<string>(Failure.Business("550 5.1.1 The mailbox does not exist")));
        return Task.FromResult(Result.Ok($"demo-{email.Id:N}"));
    }
}
