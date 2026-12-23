namespace Lynxford.Conventions.Tests;

public class ResultAssertionsTests
{
    private static readonly Result<int> Taken = Failure.Conflict("The code is taken.", "Taken");

    [Fact]
    public void ShouldSucceed_gives_the_value() => Assert.Equal(5, Result.Ok(5).ShouldSucceed());

    [Fact]
    public void ShouldFail_gives_the_failure()
    {
        Assert.Equal("The code is taken.", Taken.ShouldFail(FailureKind.Conflict).Message);
        Assert.Equal("The code is taken.", Taken.ShouldFail(FailureKind.Conflict, "Taken").Message);
    }

    [Fact]
    public void A_success_where_a_failure_was_expected_fails_the_test() =>
        Assert.Equal("Expected Conflict, got a success.", MessageOf(() => Result.Ok().ShouldFail(FailureKind.Conflict)));

    [Fact]
    public void The_message_shows_the_failure_that_came_instead()
    {
        const string Actual = "got Conflict (Taken): The code is taken.";

        Assert.Equal($"Expected a success, {Actual}", MessageOf(() => Taken.ShouldSucceed()));
        Assert.Equal($"Expected NotFound, {Actual}", MessageOf(() => Taken.ShouldFail(FailureKind.NotFound)));
        Assert.Equal($"Expected Conflict (Other), {Actual}", MessageOf(() => Taken.ShouldFail(FailureKind.Conflict, "Other")));
    }

    private static string MessageOf(Action assertion) => Assert.ThrowsAny<Exception>(assertion).Message;
}
