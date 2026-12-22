using Lynxford.Conventions.Tests.Samples.Shop;
using Lynxford.Operations;
using Mediator;

namespace Lynxford.Conventions.Tests.Samples.Pipeline;

// Breaks the convention: the answer holds entities, however deep they are wrapped.
internal sealed record ListOrders : IReadOperation<Result<List<Order>>>
{
    public static string Permission => "Orders.View";

    internal sealed class Handler : IQueryHandler<ListOrders, Result<List<Order>>>
    {
        public ValueTask<Result<List<Order>>> Handle(ListOrders query, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Result.Ok(new List<Order>()));
    }
}
