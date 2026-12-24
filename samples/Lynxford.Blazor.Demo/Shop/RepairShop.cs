namespace Lynxford.Blazor.Demo.Shop;

/// <summary>The whole back end: orders in memory, the same ones after every start.</summary>
public sealed class RepairShop
{
    private static readonly string[] Names = ["Ada Marsh", "Ben Okoro", "Clara Voss", "Dan Reyes", "Elif Kaya", "Finn Holm", "Grace Liu", "Hugo Brandt"];
    private static readonly string[] Bikes = ["Canyon Endurace", "Trek Marlin 7", "Brompton C Line", "Giant Escape 3", "Cube Nuroad", "Specialized Turbo Vado"];
    private readonly Dictionary<int, RepairOrder> orders;
    private readonly Lock gate = new();

    public RepairShop(TimeProvider time)
    {
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        orders = Enumerable.Range(1, 1200).ToDictionary(i => i, i => new RepairOrder
        {
            Id = i,
            Customer = Names[i * 7 % Names.Length],
            Bike = Bikes[i * 5 % Bikes.Length],
            Phone = $"+44 20 7946 {i:0000}",
            Status = (OrderStatus)(i * 3 % 4),
            Jobs = (Jobs)(1 + i % 15),
            MechanicId = i % 5 == 0 ? null : 1 + i % Mechanics.Count,
            DueDate = today.AddDays(i % 30 - 5),
            DueTime = i / 13 % 3 == 0 ? null : new TimeOnly(8 + i / 7 % 10, i % 2 * 30),
            Price = 25 + i * 37 % 400,
            Urgent = i % 11 == 0,
        });
    }

    public static IReadOnlyList<Mechanic> Mechanics { get; } = [new(1, "Iris Novak"), new(2, "Jonas Weber"), new(3, "Kemi Adeyemi")];

    /// <summary>Every operation takes a second and a half, to see what the page does meanwhile.</summary>
    public bool Slow { get; set; }

    public Task WaitAsync(CancellationToken ct) => Slow ? Task.Delay(1500, ct) : Task.CompletedTask;

    public IReadOnlyList<RepairOrder> All()
    {
        lock (gate) return [.. orders.Values];
    }

    public RepairOrder? Find(int id)
    {
        lock (gate) return orders.GetValueOrDefault(id);
    }

    public int Add(RepairOrder order)
    {
        lock (gate)
        {
            var id = orders.Keys.Max() + 1;
            orders[id] = order with { Id = id };
            return id;
        }
    }

    /// <summary>False when someone has saved the order since <paramref name="version"/>.</summary>
    public bool Update(int id, int version, Func<RepairOrder, RepairOrder> change)
    {
        lock (gate)
        {
            if (orders[id].Version != version) return false;
            orders[id] = change(orders[id]) with { Version = version + 1 };
            return true;
        }
    }

    public bool Remove(int id)
    {
        lock (gate) return orders.Remove(id);
    }
}
