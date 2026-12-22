using Lynxford.Conventions.Tests.Samples.Shop;
using Lynxford.Operations;
using Mediator;

namespace Lynxford.Conventions.Tests.Samples.Pipeline;

// Keeps the convention: a DTO.
internal sealed record GetOrder : IReadOperation<Result<OrderDto>>
{
    public static string Permission => "Orders.View";

    internal sealed class Handler : IQueryHandler<GetOrder, Result<OrderDto>>
    {
        public ValueTask<Result<OrderDto>> Handle(GetOrder query, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Result.Ok(new OrderDto(1)));
    }
}
