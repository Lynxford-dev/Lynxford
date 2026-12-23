using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Demo.Shop;

public sealed record FindOrders(OrderStatus Status, int Page, int PageSize) : IReadOperation<Result<OrdersPage>>
{
    public static string Permission => "orders.read";

    internal sealed class Handler(RepairShop shop) : IQueryHandler<FindOrders, Result<OrdersPage>>
    {
        public async ValueTask<Result<OrdersPage>> Handle(FindOrders query, CancellationToken cancellationToken)
        {
            await shop.WaitAsync(cancellationToken);
            var found = shop.All().Where(o => o.Status == query.Status).ToList();
            return new OrdersPage([.. found.Skip(query.Page * query.PageSize).Take(query.PageSize)], found.Count);
        }
    }
}

public sealed record OrdersPage(IReadOnlyList<RepairOrder> Orders, int Total);
