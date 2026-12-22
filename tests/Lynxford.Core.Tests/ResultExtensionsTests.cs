namespace Lynxford.Core.Tests;

public class ResultExtensionsTests
{
    [Fact]
    public async Task Then_reads_the_value_after_the_step()
    {
        var version = 1;

        async Task<Result> StepAsync()
        {
            await Task.Yield();
            version = 2;
            return Result.Ok();
        }

        var result = await StepAsync().Then(() => version);

        Assert.Equal(2, result.Value);
    }

    [Fact]
    public async Task Then_passes_a_failure_through_without_reading_the_value()
    {
        var failure = Failure.Conflict("Changed by someone else");

        var result = await Task.FromResult(Result.Fail(failure)).Then<int>(() => throw new InvalidOperationException());

        Assert.Same(failure, result.Failure);
    }

    [Fact]
    public async Task An_exception_from_the_value_is_thrown()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Task.FromResult(Result.Ok()).Then<int>(() => throw new InvalidOperationException()));
    }
}
