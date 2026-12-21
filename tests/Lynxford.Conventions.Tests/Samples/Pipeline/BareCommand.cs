using Mediator;

namespace Lynxford.Conventions.Tests.Samples.Pipeline;

// Breaks two conventions: a bare command, and a public handler for it.
#pragma warning disable CA1515 // public on purpose: the sample of a handler that HandlersAreInternal must name
public sealed record BareCommand : ICommand<Result>;

public sealed class BareCommandHandler : ICommandHandler<BareCommand, Result>
#pragma warning restore CA1515
{
    public ValueTask<Result> Handle(BareCommand command, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Result.Ok());
}
