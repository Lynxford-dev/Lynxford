namespace Lynxford.Operations.Tests;

public sealed class OperationCacheTests : IDisposable
{
    private static readonly TimeSpan Day = TimeSpan.FromDays(1);

    private readonly OperationCache cache = new();
    private int calls;

    public void Dispose() => cache.Dispose();

    [Fact]
    public async Task An_equal_request_gets_the_remembered_answer()
    {
        var first = await AskAsync(new GetBalance(1, 2026));
        var again = await AskAsync(new GetBalance(1, 2026));

        Assert.Same(first, again);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Another_argument_or_another_operation_is_asked_on_its_own()
    {
        await AskAsync(new GetBalance(1, 2026));
        await AskAsync(new GetBalance(1, 2027));
        await AskAsync(new GetDebt(1, 2026));

        Assert.Equal(3, calls);
    }

    [Fact]
    public async Task A_failure_is_not_remembered()
    {
        var down = await AskAsync(new GetBalance(1, 2026), answer: Failure.Business("The service is down."));
        var up = await AskAsync(new GetBalance(1, 2026));

        Assert.False(down.IsSuccess);
        Assert.True(up.IsSuccess);
    }

    [Fact]
    public async Task Dropping_a_group_forgets_all_its_answers_and_no_others()
    {
        await AskAsync(new GetBalance(1, 2026));
        await AskAsync(new GetBalance(1, 2027));
        await AskAsync(new GetBalance(2, 2026));

        cache.Drop("client:1");
        calls = 0;
        await AskAsync(new GetBalance(1, 2026));
        await AskAsync(new GetBalance(1, 2027));
        await AskAsync(new GetBalance(2, 2026));

        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Dropping_everything_forgets_every_group()
    {
        await AskAsync(new GetBalance(1, 2026));
        await AskAsync(new GetBalance(2, 2026));

        cache.DropAll();
        await AskAsync(new GetBalance(1, 2026));
        await AskAsync(new GetBalance(2, 2026));

        Assert.Equal(4, calls);
    }

    [Fact]
    public async Task An_answer_that_was_loading_during_a_drop_is_given_but_not_remembered()
    {
        var stale = await cache.GetOrLoadAsync(new GetBalance(1, 2026), "client:1", Day, _ =>
        {
            cache.Drop("client:1");
            return Task.FromResult(Result.Ok(100));
        }, default);

        Assert.Equal(100, stale.Value);
        await AskAsync(new GetBalance(1, 2026));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task An_answer_is_forgotten_when_its_lifetime_ends()
    {
        await AskAsync(new GetBalance(1, 2026), lifetime: TimeSpan.FromMilliseconds(20));
        await Task.Delay(200);
        await AskAsync(new GetBalance(1, 2026));

        Assert.Equal(2, calls);
    }

    private async Task<Result<int>> AskAsync(IClientRead request, TimeSpan? lifetime = null, Result<int>? answer = null) =>
        await cache.GetOrLoadAsync(request, $"client:{request.ClientId}", lifetime ?? Day, _ =>
        {
            calls++;
            return Task.FromResult(answer ?? calls);
        }, default);

    internal interface IClientRead : IReadOperation<Result<int>>
    {
        int ClientId { get; }
    }

    internal sealed record GetBalance(int ClientId, int Year) : IClientRead
    {
        public static string Permission => "Clients.View";
    }

    internal sealed record GetDebt(int ClientId, int Year) : IClientRead
    {
        public static string Permission => "Clients.View";
    }
}
