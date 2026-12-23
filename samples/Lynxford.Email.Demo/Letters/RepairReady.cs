using System.ComponentModel.DataAnnotations;

namespace Lynxford.Email.Demo.Letters;

[Display(Name = "The bike is ready", Description = "A mechanic closes the repair", GroupName = "Repairs")]
public sealed record RepairReady(string Customer, string Bike, IReadOnlyList<RepairReady.Work> Works, string Link) : ILetter<RepairReady>
{
    public static IReadOnlyList<RepairReady> Samples { get; } =
    [
        new("Olena", "Trek Domane", [new("Brake pads", 420), new("Chain and cassette", 2150), new("Wheel truing", 350)], "https://velo.example/repairs/1042"),
        new("Богдан", "Україна, 1984", [new("Нова камера", 180)], "https://velo.example/repairs/1043"),
    ];

    public string Subject => $"{Bike} is ready to ride";

    public decimal Total => Works.Sum(w => w.Price);

    public sealed record Work(string Name, decimal Price);
}
