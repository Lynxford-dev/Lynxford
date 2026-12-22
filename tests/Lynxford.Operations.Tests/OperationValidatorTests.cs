using System.Reflection;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Operations.Tests;

public class OperationValidatorTests
{
    [Fact]
    public void Only_the_validators_nested_in_a_request_are_registered()
    {
        var services = new ServiceCollection().AddOperationValidators(new Types(typeof(RenameNote.Validator), typeof(TitleValidator)));

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
        Assert.IsType<RenameNote.Validator>(Assert.Single(provider.GetServices<IValidator<RenameNote>>()));
        Assert.Empty(provider.GetServices<IValidator<string>>());
    }

    [Fact]
    public void A_top_level_validator_of_an_operation_fails_the_start()
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddOperationValidators(new Types(typeof(RenameNote.Validator), typeof(DeleteNoteValidator))));

        Assert.Contains("DeleteNoteValidator", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("RenameNote", error.Message, StringComparison.Ordinal);
    }

    // An assembly of just these types: the misplaced validator below would fail every other test's registration.
    private sealed class Types(params Type[] types) : Assembly
    {
        public override Type[] GetTypes() => types;
    }

    internal sealed record RenameNote(string Title)
    {
        internal sealed class Validator : AbstractValidator<RenameNote>
        {
            public Validator() => RuleFor(x => x.Title).SetValidator(new TitleValidator(80));
        }
    }
}

internal sealed record DeleteNote(string Title) : IOperation<Result>
{
    public static string Permission => "Notes.Delete";

    internal sealed class Handler : ICommandHandler<DeleteNote, Result>
    {
        public ValueTask<Result> Handle(DeleteNote command, CancellationToken cancellationToken) => ValueTask.FromResult(Result.Ok());
    }
}

// Misplaced: it checks a whole operation, so it belongs inside DeleteNote.
internal sealed class DeleteNoteValidator : AbstractValidator<DeleteNote>;

// A part built by hand: the container has no int to give it and would fail on build.
internal sealed class TitleValidator : AbstractValidator<string>
{
    public TitleValidator(int maxLength) => RuleFor(x => x).MaximumLength(maxLength);
}
