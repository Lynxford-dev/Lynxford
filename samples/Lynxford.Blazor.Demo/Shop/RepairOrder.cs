namespace Lynxford.Blazor.Demo.Shop;

/// <summary>A bicycle left for repair.</summary>
public sealed record RepairOrder
{
    public required int Id { get; init; }
    public required string Customer { get; init; }
    public required string Bike { get; init; }
    public string? Phone { get; init; }
    public OrderStatus Status { get; init; }
    public Jobs Jobs { get; init; }
    public int? MechanicId { get; init; }
    public DateOnly? DueDate { get; init; }
    /// <summary>When the customer comes for it, if an hour was agreed.</summary>
    public TimeOnly? DueTime { get; init; }
    public decimal? Price { get; init; }
    public bool Urgent { get; init; }
    public string? Notes { get; init; }

    /// <summary>Goes up with every save, as a row version does.</summary>
    public int Version { get; init; } = 1;
}

public enum OrderStatus { New, InWork, WaitsForParts, Ready }

[Flags]
public enum Jobs { None = 0, Brakes = 1, Gears = 2, Wheels = 4, Wash = 8 }

public sealed record Mechanic(int Id, string Name);
