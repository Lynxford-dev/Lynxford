using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Demo.Shop;

/// <summary>The urgent orders that are to be ready on these days.</summary>
public sealed record ListDue(DateOnly From, DateOnly To, int? MechanicId) : IReadOperation<Result<IReadOnlyList<RepairOrder>>>
{
    public static string Permission => "orders.read";

    internal sealed class Handler(RepairShop shop) : IQueryHandler<ListDue, Result<IReadOnlyList<RepairOrder>>>
    {
        public async ValueTask<Result<IReadOnlyList<RepairOrder>>> Handle(ListDue query, CancellationToken cancellationToken)
        {
            await shop.WaitAsync(cancellationToken);
            return shop.All()
                .Where(o => o.Urgent && o.DueDate >= query.From && o.DueDate <= query.To)
                .Where(o => query.MechanicId is null || o.MechanicId == query.MechanicId)
                .ToList();
        }
    }
}
