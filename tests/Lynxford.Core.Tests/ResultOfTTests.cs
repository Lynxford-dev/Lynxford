namespace Lynxford.Core.Tests;

public class ResultOfTTests
{
    [Fact]
    public void A_value_converts_to_a_successful_result()
    {
        Result<string> result = "Acme";

        Assert.True(result.IsSuccess);
        Assert.Equal("Acme", result.Value);
    }

    [Fact]
    public void A_failure_converts_to_a_failed_result_without_a_value()
    {
        Result<string> result = Failure.NotFound("No such client");

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal(FailureKind.NotFound, result.Failure.Kind);
    }

    [Fact]
    public void Ok_takes_a_value_typed_as_an_interface()
    {
        IReadOnlyList<int> numbers = [1, 2];

        var result = Result.Ok<IReadOnlyList<int>>(numbers);

        Assert.Same(numbers, result.Value);
    }

    [Fact]
    public void Fail_refuses_a_missing_failure()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Fail<string>(null!));
    }

    [Fact]
    public void After_a_success_check_the_value_needs_no_null_handling()
    {
        Result<string> result = "Acme";

        // Compiles under TreatWarningsAsErrors only because IsSuccess tells the compiler Value is set.
        var length = result.IsSuccess ? result.Value.Length : 0;

        Assert.Equal(4, length);
    }

    [Fact]
    public void Code_that_takes_a_Result_handles_a_Result_of_T_too()
    {
        // Compiles without `!` only because IsSuccess tells the compiler Failure is set — through the base type too.
        static FailureKind KindOf(Result result) => result.IsSuccess ? default : result.Failure.Kind;

        Result<string> result = Failure.Forbidden("No access");

        Assert.Equal(FailureKind.Forbidden, KindOf(result));
    }

    [Fact]
    public void A_failure_passes_up_from_a_Result_of_T_without_null_handling()
    {
        static Result<int> Inner() => Failure.NotFound("Nothing");

        static Result Outer()
        {
            var inner = Inner();
            if (!inner.IsSuccess) return inner.Failure;
            return Result.Ok();
        }

        Assert.Equal(FailureKind.NotFound, Outer().Failure?.Kind);
    }

    [Fact]
    public void A_validation_failure_names_its_field()
    {
        Result<string> result = Failure.Validation("Required", field: "Name");

        Assert.Equal([new FieldError("Name", "Required")], result.Failure?.Errors);
    }
}
