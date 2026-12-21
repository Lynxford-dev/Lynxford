using FluentValidation;

namespace Lynxford.Conventions.Tests.Samples;

internal sealed class ValidatedRequestValidator : AbstractValidator<ValidatedRequest>
{
    public ValidatedRequestValidator() => RuleFor(x => x.Name).NotEmpty();
}
