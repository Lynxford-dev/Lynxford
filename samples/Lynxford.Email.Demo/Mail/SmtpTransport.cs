using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MimeKit.Utils;

namespace Lynxford.Email.Demo.Mail;

// A whole transport for any mail server. Its settings are in the section "Mail".
internal sealed class SmtpTransport(ISmtpSettings smtp, MailServiceSwitch mail) : IEmailTransport
{
    public async Task<Result<string>> SendAsync(OutgoingEmail email, CancellationToken ct)
    {
        if (mail.IsDown) throw new HttpRequestException("503 Service Unavailable");

        var body = new BodyBuilder { HtmlBody = email.Html, TextBody = email.Text };
        foreach (var picture in email.Pictures)
        {
            using var content = new MemoryStream(picture.Content.ToArray());
            var part = await body.LinkedResources.AddAsync($"{picture.Id[..8]}.{picture.ContentType["image/".Length..]}", content, ContentType.Parse(picture.ContentType), ct);
            part.ContentId = picture.Id;
        }
        using var message = new MimeMessage { Subject = email.Subject, Body = body.ToMessageBody(), MessageId = MimeUtils.GenerateMessageId("velo.example") };
        message.From.Add((MailboxAddress)email.From);
        message.To.Add(MailboxAddress.Parse(email.To));
        if (email.ReplyTo is not null) message.ReplyTo.Add((MailboxAddress)email.ReplyTo);

        using var client = new SmtpClient();
        // Auto takes no encryption for an answer, and the password would follow in the clear.
        var security = smtp.Port == 465 ? SecureSocketOptions.SslOnConnect
            : smtp.User is { Length: > 0 } ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto;
        await client.ConnectAsync(smtp.Host!, smtp.Port, security, ct);
        if (smtp.User is { Length: > 0 } user)
            await client.AuthenticateAsync(user, smtp.Password ?? "", ct);
        try
        {
            await client.SendAsync(new SendRequest(message), ct);
        }
        catch (SmtpCommandException e) when (e.ErrorCode == SmtpErrorCode.RecipientNotAccepted && (int)e.StatusCode >= 500)
        {
            return Failure.Business(e.Message);
        }
        await client.DisconnectAsync(quit: true, ct);
        return message.MessageId;
    }
}
