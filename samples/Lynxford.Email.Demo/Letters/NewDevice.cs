using System.ComponentModel.DataAnnotations;

namespace Lynxford.Email.Demo.Letters;

[Display(Name = "Sign-in from a new device", Description = "Somebody signs in from a browser not seen before", GroupName = "Account")]
public sealed record NewDevice(string Browser, string City, DateTime At) : ILetter<NewDevice>
{
    public static IReadOnlyList<NewDevice> Samples { get; } = [new("Firefox on Windows", "Lviv, Ukraine", new(2026, 12, 23, 18, 40, 0, DateTimeKind.Utc))];

    public string Subject => "A sign-in from a new device";
}
