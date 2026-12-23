using System.ComponentModel.DataAnnotations;

namespace Lynxford.Email.Demo.Letters;

[Display(Name = "Confirm the address", Description = "Right after signing up", GroupName = "Account")]
public sealed record ConfirmEmail(string Name, string Code, string Link) : ILetter<ConfirmEmail>
{
    public static IReadOnlyList<ConfirmEmail> Samples { get; } = [new("Olena", "482913", "https://velo.example/confirm?user=71&token=CfDJ8Kq0x7dVhN2pLr4mWz9sT1bYcE6uFgHaJkQoPiR")];

    public string Subject => $"{Code} is your code for Velo";

    public TimeSpan? ValidFor => TimeSpan.FromHours(24);

    public TimeSpan Cooldown => TimeSpan.FromMinutes(1);
}
