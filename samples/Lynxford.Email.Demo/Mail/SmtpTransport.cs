using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MimeKit.Utils;

namespace Lynxford.Email.Demo.Mail;

// A whole transport for any mail server. Settings: Mail:Host, Mail:Port, Mail:User, Mail:Password.
internal sealed class SmtpTransport(IConfiguration configuration, MailServiceSwitch mail) : IEmailTransport
{
    public async Task<Result<string>> SendAsync(OutgoingEmail email, CancellationToken ct)
    {
        if (mail.IsDown) throw new HttpRequestException("503 Service Unavailable");

        var body = new BodyBuilder { HtmlBody = email.Html, TextBody = email.Text };
        foreach (var picture in email.Pictures)
        {
            using var content = new MemoryStream(picture.Content.ToArray());
            var part = await body.LinkedResources.AddAsync($"{picture.Id[..8]}.png", content, ContentType.Parse(picture.ContentType), ct);
            part.ContentId = picture.Id;
        }
        using var message = new MimeMessage { Subject = email.Subject, Body = body.ToMessageBody(), MessageId = MimeUtils.GenerateMessageId("velo.example") };
        message.From.Add((MailboxAddress)email.From);
        message.To.Add(MailboxAddress.Parse(email.To));
        if (email.ReplyTo is not null) message.ReplyTo.Add((MailboxAddress)email.ReplyTo);

        using var client = new SmtpClient();
        await client.ConnectAsync(configuration["Mail:Host"]!, configuration.GetValue("Mail:Port", 25), SecureSocketOptions.Auto, ct);
        if (configuration["Mail:User"] is { Length: > 0 } user)
            await client.AuthenticateAsync(user, configuration["Mail:Password"] ?? "", ct);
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
