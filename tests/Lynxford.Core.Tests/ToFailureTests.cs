using FluentValidation;

namespace Lynxford.Core.Tests;

public class ToFailureTests
{
    private sealed record Contact(string Name, string? Email);

    private sealed record SignUp(string Name, List<Contact> Contacts);

    private sealed class SignUpValidator : AbstractValidator<SignUp>
    {
        public SignUpValidator()
        {
            RuleFor(x => x.Name).NotEmpty().WithMessage("Name is required.");
            RuleForEach(x => x.Contacts).ChildRules(c =>
                c.RuleFor(x => x.Email).EmailAddress().WithMessage("Email is wrong."));
        }
    }

    [Fact]
    public void A_valid_request_gives_no_failure()
    {
        var result = new SignUpValidator().Validate(new SignUp("Acme", [new Contact("Ann", "ann@acme.test")]));

        Assert.Null(result.ToFailure());
    }

    [Fact]
    public void An_invalid_request_gives_one_failure_with_every_broken_field()
    {
        var result = new SignUpValidator().Validate(new SignUp("", [new Contact("Ann", "not-an-email")]));

        var failure = result.ToFailure();

        Assert.Equal(FailureKind.Validation, failure?.Kind);
        Assert.Equal(["Name", "Contacts[0].Email"], failure?.Errors.Select(e => e.Field));
    }
}
