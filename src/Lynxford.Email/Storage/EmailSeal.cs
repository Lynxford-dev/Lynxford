using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace Lynxford.Email;

// Encrypts what is written in a letter: reset links and codes must not be readable in the database or its backups.
internal sealed class EmailSeal(IDataProtectionProvider dataProtection)
{
    private readonly IDataProtector protector = dataProtection.CreateProtector("Lynxford.Email");

    public byte[] Close(string text) => protector.Protect(Encoding.UTF8.GetBytes(text));

    public byte[] Close(EmailBody body) => protector.Protect(JsonSerializer.SerializeToUtf8Bytes(body));

    public string Open(byte[] text) => Encoding.UTF8.GetString(protector.Unprotect(text));

    public EmailBody OpenBody(byte[] body) => JsonSerializer.Deserialize<EmailBody>(protector.Unprotect(body))!;

    // For the journal: letters sealed with lost keys still show who got them and when.
    public string? TryOpen(byte[] text) => Try(() => Open(text));

    public EmailBody? TryOpenBody(byte[] body) => Try(() => OpenBody(body));

    private static T? Try<T>(Func<T> open) where T : class
    {
        try
        {
            return open();
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
