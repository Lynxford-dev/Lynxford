using FluentValidation;

namespace Lynxford.Conventions.Tests.Samples;

internal sealed class InheritedValidatorRequestValidator : AppValidator<InheritedValidatorRequest>
{
    public InheritedValidatorRequestValidator() => RuleFor(x => x.Name).NotEmpty();
}
