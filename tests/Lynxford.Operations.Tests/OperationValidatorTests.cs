using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Operations.Tests;

public class OperationValidatorTests
{
    [Fact]
    public void Only_the_validators_nested_in_a_request_are_registered()
    {
        var services = new ServiceCollection().AddOperationValidators(typeof(OperationValidatorTests).Assembly);

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
        Assert.IsType<RenameNote.Validator>(Assert.Single(provider.GetServices<IValidator<RenameNote>>()));
        Assert.Empty(provider.GetServices<IValidator<string>>());
    }

    internal sealed record RenameNote(string Title)
    {
        internal sealed class Validator : AbstractValidator<RenameNote>
        {
            public Validator() => RuleFor(x => x.Title).SetValidator(new TitleValidator(80));
        }
    }
}

// A part built by hand: the container has no int to give it and would fail on build.
internal sealed class TitleValidator : AbstractValidator<string>
{
    public TitleValidator(int maxLength) => RuleFor(x => x).MaximumLength(maxLength);
}
