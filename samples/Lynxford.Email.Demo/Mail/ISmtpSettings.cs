namespace Lynxford.Email.Demo.Mail;

internal interface ISmtpSettings
{
    string? Host { get; }
    int Port { get; }
    string? User { get; }
    string? Password { get; }
}
