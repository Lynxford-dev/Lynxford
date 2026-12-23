namespace Lynxford.Blazor.Demo.Shop;

/// <summary>What the user reads instead of the enum's names.</summary>
public static class Labels
{
    public static IReadOnlyList<LynxOption<OrderStatus>> Statuses { get; } =
    [
        new(OrderStatus.New, "New", "Nobody has looked at it yet"),
        new(OrderStatus.InWork, "In work", "On the stand right now"),
        new(OrderStatus.WaitsForParts, "Waits for parts", "Ordered, not here yet"),
        new(OrderStatus.Ready, "Ready", "The customer can come"),
    ];

    public static IReadOnlyList<LynxOption<Jobs>> Jobs { get; } =
        [new(Shop.Jobs.Brakes, "Brakes"), new(Shop.Jobs.Gears, "Gears"), new(Shop.Jobs.Wheels, "Wheels"), new(Shop.Jobs.Wash, "Wash", "Before the repair")];

    public static IReadOnlyList<LynxOption<int?>> Mechanics { get; } =
        [.. RepairShop.Mechanics.Select(m => new LynxOption<int?>(m.Id, m.Name))];

    /// <summary>Only Iris has given a photo; the others are shown by their initials.</summary>
    public static string? Photo(int? mechanic) => mechanic == 1 ? "people/iris.svg" : null;

    public static string Status(OrderStatus status) => Statuses.First(s => s.Value == status).Text;

    public static string Mechanic(int? id) => Mechanics.FirstOrDefault(m => m.Value == id)?.Text ?? "—";
}
