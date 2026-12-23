using Lynxford.Operations;
using Mediator;

namespace Lynxford.Conventions.Tests.Samples.Pipeline;

// Keeps every convention: an id, a flag and a row version are nothing a validator could check.
internal sealed record CancelOrder(Guid Id, bool Refund, byte[] RowVersion) : IOperation<Result>
{
    public static string Permission => "Orders.Place";

    internal sealed class Handler : ICommandHandler<CancelOrder, Result>
    {
        public ValueTask<Result> Handle(CancelOrder command, CancellationToken cancellationToken) => ValueTask.FromResult(Result.Ok());
    }
}
