using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lynxford.Operations.Tests;

public sealed class OperationCacheTests : IDisposable
{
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
    public async Task Another_client_another_argument_or_another_operation_is_asked_on_its_own()
    {
        await AskAsync(new GetBalance(1, 2026));
        await AskAsync(new GetBalance(2, 2026));
        await AskAsync(new GetBalance(1, 2027));
        await AskAsync(new GetDebt(1, 2026));

        Assert.Equal(4, calls);
    }

    [Fact]
    public async Task A_failure_is_not_remembered()
    {
        var down = await AskAsync(new GetBalance(1, 2026), Failure.Business("The service is down."));
        var up = await AskAsync(new GetBalance(1, 2026));

        Assert.False(down.IsSuccess);
        Assert.True(up.IsSuccess);
    }

    [Fact]
    public async Task Dropping_an_operation_forgets_it_for_every_client_and_no_other_operation()
    {
        await AskAllAsync();

        cache.Drop<GetBalance>();

        Assert.Equal(2, await AskAllAsync()); // both balances
    }

    [Fact]
    public async Task Dropping_one_client_of_an_operation_leaves_the_others()
    {
        await AskAllAsync();

        cache.Drop<GetBalance>(r => r.ClientId == 1);

        Assert.Equal(1, await AskAllAsync());
    }

    [Fact]
    public async Task Dropping_by_an_interface_covers_every_operation_that_has_it()
    {
        await AskAllAsync();

        cache.Drop<IAboutClient>(r => r.ClientId == 1);

        Assert.Equal(2, await AskAllAsync()); // the balance and the debt of client 1
    }

    [Fact]
    public async Task Dropping_everything_forgets_everything()
    {
        await AskAllAsync();

        cache.DropAll();

        Assert.Equal(4, await AskAllAsync());
    }

    [Fact]
    public async Task An_answer_that_was_loading_during_a_drop_is_given_but_not_remembered()
    {
        var stale = await new CacheBehavior<GetBalance, Result<int>>(cache).Handle(new GetBalance(1, 2026), (_, _) =>
        {
            cache.Drop<GetBalance>();
            return ValueTask.FromResult(Result.Ok(100));
        }, default);

        Assert.Equal(100, stale.Value);
        await AskAsync(new GetBalance(1, 2026));
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task A_drop_about_another_client_does_not_touch_an_answer_that_is_loading()
    {
        await new CacheBehavior<GetBalance, Result<int>>(cache).Handle(new GetBalance(1, 2026), (_, _) =>
        {
            cache.Drop<IAboutClient>(r => r.ClientId == 2);
            return ValueTask.FromResult(Result.Ok(100));
        }, default);

        Assert.Equal(100, (await AskAsync(new GetBalance(1, 2026))).Value);
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task An_answer_is_forgotten_when_its_time_ends()
    {
        await AskAsync(new GetRate(1));
        await Task.Delay(200);
        await AskAsync(new GetRate(1));

        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task In_the_pipeline_only_a_cached_read_is_remembered_and_access_is_checked_every_time()
    {
        var access = new Access();
        await using var provider = Services(access).BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var first = await sender.Send(new GetTicket(1));
        Assert.Equal(first.Value, (await sender.Send(new GetTicket(1))).Value);
        Assert.NotEqual((await sender.Send(new GetFreshTicket(1))).Value, (await sender.Send(new GetFreshTicket(1))).Value);

        access.Allowed = false;
        Assert.Equal(FailureKind.Forbidden, (await sender.Send(new GetTicket(1))).Failure!.Kind);
    }

    [Fact]
    public async Task A_step_registered_behind_the_cache_stops_the_start()
    {
        var right = Host.CreateEmptyApplicationBuilder(new());
        foreach (var service in Services(new Access())) right.Services.Add(service);
        using (var host = right.Build()) await host.StartAsync();

        var services = Services(new Access());
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        await using var provider = services.BuildServiceProvider();
        var check = Assert.IsType<StartupCheck>(provider.GetServices<IHostedService>().Last());

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => check.StartingAsync(default));
        Assert.Contains("AddOperationCache last", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Operations_whose_permissions_nobody_asks_for_stop_the_start()
    {
        var services = new ServiceCollection();
        services.AddMediator((MediatorOptions o) => o.ServiceLifetime = ServiceLifetime.Scoped);
        services.AddOperationScopes();
        foreach (var step in services.Where(s => s.ImplementationType is { IsGenericType: true } t && t.GetGenericTypeDefinition() == typeof(AuthorizationBehavior<,>)).ToList())
            services.Remove(step);
        await using var provider = services.BuildServiceProvider();
        var check = Assert.IsType<StartupCheck>(provider.GetRequiredService<IHostedService>());

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => check.StartingAsync(default));
        Assert.Contains("AuthorizationBehavior", error.Message, StringComparison.Ordinal);
    }

    private static ServiceCollection Services(Access access)
    {
        var services = new ServiceCollection();
        services.AddMediator((MediatorOptions o) =>
        {
            o.ServiceLifetime = ServiceLifetime.Scoped;
            o.PipelineBehaviors = [typeof(ScopedSenderTests.AppStep<,>)];
        });
        services.AddOperationScopes();
        services.AddScoped<ScopedSenderTests.UnitOfWork>();
        services.AddSingleton<IPermissionChecker>(access);
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
        services.AddOperationCache();
        return services;
    }

    // Two clients' balances, a debt and a rate; how many of them were really asked for.
    private async Task<int> AskAllAsync()
    {
        calls = 0;
        await AskAsync(new GetBalance(1, 2026));
        await AskAsync(new GetBalance(2, 2026));
        await AskAsync(new GetDebt(1, 2026));
        await AskAsync(new GetDebt(3, 2026));
        return calls;
    }

    private async Task<Result<int>> AskAsync<TRead>(TRead request, Result<int>? answer = null)
        where TRead : IReadOperation<Result<int>>, ICached =>
        await new CacheBehavior<TRead, Result<int>>(cache).Handle(
            request, (_, _) => ValueTask.FromResult(answer ?? ++calls), default);

    internal interface IAboutClient
    {
        int ClientId { get; }
    }

    internal sealed record GetBalance(int ClientId, int Year) : IReadOperation<Result<int>>, IAboutClient, ICached
    {
        public static string Permission => "Clients.View";
        public static TimeSpan CacheFor => TimeSpan.FromHours(1);
    }

    internal sealed record GetDebt(int ClientId, int Year) : IReadOperation<Result<int>>, IAboutClient, ICached
    {
        public static string Permission => "Clients.View";
        public static TimeSpan CacheFor => TimeSpan.FromHours(1);
    }

    internal sealed record GetRate(int Day) : IReadOperation<Result<int>>, ICached
    {
        public static string Permission => "Rates.View";
        public static TimeSpan CacheFor => TimeSpan.FromMilliseconds(20);
    }

    internal sealed record GetTicket(int Id) : IReadOperation<Result<Guid>>, ICached
    {
        public static string Permission => "Tickets.View";
        public static TimeSpan CacheFor => TimeSpan.FromHours(1);

        internal sealed class Handler : IQueryHandler<GetTicket, Result<Guid>>
        {
            public ValueTask<Result<Guid>> Handle(GetTicket query, CancellationToken cancellationToken) => new(Result.Ok(Guid.NewGuid()));
        }
    }

    internal sealed record GetFreshTicket(int Id) : IReadOperation<Result<Guid>>
    {
        public static string Permission => "Tickets.View";

        internal sealed class Handler : IQueryHandler<GetFreshTicket, Result<Guid>>
        {
            public ValueTask<Result<Guid>> Handle(GetFreshTicket query, CancellationToken cancellationToken) => new(Result.Ok(Guid.NewGuid()));
        }
    }

    internal sealed class Access : IPermissionChecker
    {
        public bool Allowed { get; set; } = true;

        public Task<bool> HasAsync(string permission, CancellationToken ct) => Task.FromResult(Allowed);
    }
}
