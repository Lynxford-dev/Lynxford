using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Demo.Shop;

public sealed record ListOrders(string? Search, IReadOnlyList<OrderStatus> Statuses, string? Sort, bool Descending, int Skip, int Take)
    : IReadOperation<Result<PagedList<RepairOrder>>>
{
    public static string Permission => "orders.read";

    internal sealed class Handler(RepairShop shop) : IQueryHandler<ListOrders, Result<PagedList<RepairOrder>>>
    {
        public async ValueTask<Result<PagedList<RepairOrder>>> Handle(ListOrders query, CancellationToken cancellationToken)
        {
            await shop.WaitAsync(cancellationToken);
            if (query.Search == "break") return Failure.Business("The search is closed for today.");
            var words = (query.Search ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var found = shop.All()
                .Where(o => query.Statuses.Count == 0 || query.Statuses.Contains(o.Status))
                .Where(o => words.All(w => $"{o.Id} {o.Customer} {o.Bike}".Contains(w, StringComparison.CurrentCultureIgnoreCase)))
                .ToList();
            Func<RepairOrder, object?> by = query.Sort switch
            {
                "customer" => o => o.Customer,
                "due" => o => o.DueDate,
                "price" => o => o.Price,
                "status" => o => o.Status,
                _ => o => o.Id,
            };
            var sorted = query.Descending ? found.OrderByDescending(by) : found.OrderBy(by);
            return new PagedList<RepairOrder>([.. sorted.Skip(query.Skip).Take(query.Take)], found.Count);
        }
    }
}
