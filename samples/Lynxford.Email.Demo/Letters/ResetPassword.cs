using System.ComponentModel.DataAnnotations;

namespace Lynxford.Email.Demo.Letters;

[Display(Name = "Reset the password", Description = "“Forgot the password?” on the sign-in page", GroupName = "Account")]
public sealed record ResetPassword(string Link) : ILetter<ResetPassword>
{
    public static IReadOnlyList<ResetPassword> Samples { get; } = [new("https://velo.example/reset?token=CfDJ8Kq0x7dVhN2pLr4mWz9sT1bYcE6u")];

    public string Subject => "Set a new password";

    public TimeSpan? ValidFor => TimeSpan.FromHours(1);

    public TimeSpan Cooldown => TimeSpan.FromMinutes(1);
}
