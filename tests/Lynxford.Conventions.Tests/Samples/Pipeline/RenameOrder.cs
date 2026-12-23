using FluentValidation;
using Lynxford.Operations;
using Mediator;

namespace Lynxford.Conventions.Tests.Samples.Pipeline;

// Keeps every convention: a text to check, and a validator for it, on a base of the app's own.
internal sealed record RenameOrder(Guid Id, string Name) : IOperation<Result>
{
    public static string Permission => "Orders.Place";

    internal sealed class Validator : AppValidator<RenameOrder>
    {
        public Validator() => RuleFor(o => o.Name).NotEmpty();
    }

    internal sealed class Handler : ICommandHandler<RenameOrder, Result>
    {
        public ValueTask<Result> Handle(RenameOrder command, CancellationToken cancellationToken) => ValueTask.FromResult(Result.Ok());
    }
}
