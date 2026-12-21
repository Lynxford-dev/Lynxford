using Mediator;
using Lynxford.Operations;

namespace Lynxford.Conventions.Tests.Samples.Pipeline;

// Keeps every pipeline convention: an operation with an internal handler.
internal sealed record PlaceOrder(string Item) : IOperation<Result<Guid>>
{
    public static string Permission => "Orders.Place";

    internal sealed class Handler : ICommandHandler<PlaceOrder, Result<Guid>>
    {
        public ValueTask<Result<Guid>> Handle(PlaceOrder command, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Result.Ok(Guid.NewGuid()));
    }
}
