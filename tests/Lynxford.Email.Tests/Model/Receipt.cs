using System.ComponentModel.DataAnnotations;

namespace Lynxford.Email.Tests.Model;

[Display(Name = "Receipt", Description = "After an order is paid", GroupName = "Shop")]
public sealed record Receipt(string Customer, string Link) : ILetter<Receipt>
{
    // A one-pixel picture is enough to see where pictures go.
    public static readonly LetterPicture Logo = new(
        Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="), "image/png");

    public static IReadOnlyList<Receipt> Samples { get; } = [new("Олена", "https://shop.example/r/1?a=1&b=2"), new("Bob", "https://shop.example/r/2")];

    public string Subject => $"Receipt for {Customer}";
}
