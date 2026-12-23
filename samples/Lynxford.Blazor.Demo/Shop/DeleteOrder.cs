using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Demo.Shop;

public sealed record DeleteOrder(int Id) : IOperation<Result>
{
    public static string Permission => "orders.delete";

    internal sealed class Handler(RepairShop shop) : ICommandHandler<DeleteOrder, Result>
    {
        public async ValueTask<Result> Handle(DeleteOrder command, CancellationToken cancellationToken)
        {
            await shop.WaitAsync(cancellationToken);
            if (command.Id == 13) throw new InvalidOperationException("Order 13 breaks on purpose.");
            return shop.Remove(command.Id) ? Result.Ok() : Failure.NotFound("Someone has already deleted this order.");
        }
    }
}
