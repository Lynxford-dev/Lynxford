using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Demo.Shop;

public sealed record MoveOrder(int Id, int Version, OrderStatus To) : IOperation<Result>
{
    public static string Permission => "orders.save";

    internal sealed class Handler(RepairShop shop) : ICommandHandler<MoveOrder, Result>
    {
        public async ValueTask<Result> Handle(MoveOrder command, CancellationToken cancellationToken)
        {
            await shop.WaitAsync(cancellationToken);
            if (command.To == OrderStatus.Ready && shop.Find(command.Id)?.MechanicId is null)
                return Failure.Business("Nobody has worked on this bike yet.");
            return shop.Update(command.Id, command.Version, o => o with { Status = command.To })
                ? Result.Ok()
                : Failure.Conflict("Someone else has changed this order.", FailureCodes.Concurrency);
        }
    }
}
