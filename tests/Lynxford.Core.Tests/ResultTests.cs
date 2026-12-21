namespace Lynxford.Core.Tests;

public class ResultTests
{
    [Fact]
    public void Ok_is_a_success_without_a_failure()
    {
        var result = Result.Ok();

        Assert.True(result.IsSuccess);
        Assert.Null(result.Failure);
    }

    [Fact]
    public void A_failure_converts_to_a_failed_result()
    {
        Result result = Failure.Conflict("Changed by someone else");

        Assert.False(result.IsSuccess);
        Assert.Equal(FailureKind.Conflict, result.Failure.Kind);
    }

    [Fact]
    public void Fail_refuses_a_missing_failure()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Fail(null!));
    }

    [Fact]
    public void A_failure_passes_up_through_a_caller()
    {
        static Result Inner() => Failure.Forbidden("No access");

        static Result Outer()
        {
            var inner = Inner();
            if (!inner.IsSuccess) return inner.Failure;
            return Result.Ok();
        }

        Assert.Equal(FailureKind.Forbidden, Outer().Failure?.Kind);
    }
}
