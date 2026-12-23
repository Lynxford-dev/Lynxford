using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Demo.Shop;

public sealed record MoveDue(int Id, int Version, DateOnly Day, TimeOnly? Time) : IOperation<Result>
{
    public static string Permission => "orders.save";

    internal sealed class Handler(RepairShop shop) : ICommandHandler<MoveDue, Result>
    {
        public async ValueTask<Result> Handle(MoveDue command, CancellationToken cancellationToken)
        {
            await shop.WaitAsync(cancellationToken);
            if (command.Day.DayOfWeek == DayOfWeek.Sunday) return Failure.Business("The shop is closed on Sunday.");
            return shop.Update(command.Id, command.Version, o => o with { DueDate = command.Day, DueTime = command.Time })
                ? Result.Ok()
                : Failure.Conflict("Someone else has changed this order.", FailureCodes.Concurrency);
        }
    }
}
