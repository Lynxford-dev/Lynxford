using Mediator;
using Lynxford.Operations;

namespace Lynxford.Conventions.Tests.Samples.Pipeline;

// Keeps the pipeline conventions, an operation with an internal handler; breaks one: nothing checks the text.
internal sealed record PlaceOrder(string Item) : IOperation<Result<Guid>>
{
    public static string Permission => "Orders.Place";

    internal sealed class Handler : ICommandHandler<PlaceOrder, Result<Guid>>
    {
        public ValueTask<Result<Guid>> Handle(PlaceOrder command, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Result.Ok(Guid.NewGuid()));
    }
}
