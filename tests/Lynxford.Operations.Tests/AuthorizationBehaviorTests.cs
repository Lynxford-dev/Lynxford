namespace Lynxford.Operations.Tests;

public class AuthorizationBehaviorTests
{
    [Fact]
    public async Task A_caller_without_the_permission_is_refused_before_anything_runs()
    {
        var reached = false;
        var checker = new Checker(allowed: false);
        var behavior = new AuthorizationBehavior<CreateNote, Result<Guid>>(checker);

        var result = await behavior.Handle(new CreateNote("Hello"), Pipeline.Handler(() => reached = true), default);

        Assert.False(reached);
        Assert.Equal((FailureKind.Forbidden, FailureCodes.PermissionDenied), (result.Failure!.Kind, result.Failure.Code));
        Assert.Equal("Notes.Create", checker.Asked);
    }

    [Fact]
    public async Task A_caller_with_the_permission_goes_on()
    {
        var reached = false;
        var behavior = new AuthorizationBehavior<CreateNote, Result<Guid>>(new Checker(allowed: true));

        await behavior.Handle(new CreateNote("Hello"), Pipeline.Handler(() => reached = true), default);

        Assert.True(reached);
    }

    private sealed class Checker(bool allowed) : IPermissionChecker
    {
        public string? Asked { get; private set; }

        public Task<bool> HasAsync(string permission, CancellationToken ct)
        {
            Asked = permission;
            return Task.FromResult(allowed);
        }
    }
}
