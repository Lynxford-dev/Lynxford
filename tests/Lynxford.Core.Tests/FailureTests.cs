namespace Lynxford.Core.Tests;

public class FailureTests
{
    [Fact]
    public void A_validation_failure_carries_every_broken_field_and_says_them_all()
    {
        var failure = Failure.Validation([new FieldError("Name", "Name is required."), new FieldError("Email", "Email is wrong.")]);

        Assert.Equal(FailureKind.Validation, failure.Kind);
        Assert.Equal(["Name", "Email"], failure.Errors.Select(e => e.Field));
        Assert.Equal("Name is required. Email is wrong.", failure.Message);
    }

    [Fact]
    public void A_validation_failure_needs_at_least_one_field()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Failure.Validation(Array.Empty<FieldError>()));
    }

    [Fact]
    public void A_failure_without_a_code_is_coded_by_its_kind()
    {
        Assert.Equal("NotFound", Failure.NotFound("No such client").Code);
        Assert.Equal(FailureCodes.Concurrency, Failure.Conflict("Changed", FailureCodes.Concurrency).Code);
    }

    [Fact]
    public void Two_failures_with_the_same_field_errors_are_equal()
    {
        var first = Failure.Validation([new FieldError("Name", "Required")]);
        var second = Failure.Validation([new FieldError("Name", "Required")]);

        Assert.Equal(first, second);
    }
}
