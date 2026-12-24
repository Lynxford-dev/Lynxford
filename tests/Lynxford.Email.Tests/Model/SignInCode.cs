using System.ComponentModel.DataAnnotations;

namespace Lynxford.Email.Tests.Model;

[Display(Name = "A code to sign in")]
public sealed record SignInCode(string Code) : ILetter<SignInCode>
{
    public static IReadOnlyList<SignInCode> Samples { get; } = [new("482913")];

    public string Subject => $"{Code} is your code";

    public TimeSpan? ValidFor => TimeSpan.FromMinutes(10);

    public TimeSpan Cooldown => TimeSpan.FromMinutes(1);

    public string? Purpose { get; init; }
}
