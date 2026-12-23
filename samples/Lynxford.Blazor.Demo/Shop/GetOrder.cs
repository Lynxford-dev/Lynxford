using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Demo.Shop;

public sealed record GetOrder(int Id) : IReadOperation<Result<RepairOrder>>
{
    public static string Permission => "orders.read";

    internal sealed class Handler(RepairShop shop) : IQueryHandler<GetOrder, Result<RepairOrder>>
    {
        public async ValueTask<Result<RepairOrder>> Handle(GetOrder query, CancellationToken cancellationToken)
        {
            await shop.WaitAsync(cancellationToken);
            return shop.Find(query.Id) is { } order ? order : Failure.NotFound("There is no such order.");
        }
    }
}
