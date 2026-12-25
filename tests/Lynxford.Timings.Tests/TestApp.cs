using EntityFramework.Exceptions.SqlServer;
using Lynxford.Data;
using Lynxford.Data.Tests;
using Lynxford.Operations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lynxford.Timings.Tests;

// An app's registration on a database of its own. Several can share one database, as two servers do.
internal sealed class TestApp : IAsyncDisposable
{
    public static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly DateTime Start = new(2026, 1, 1, 9, 10, 0, DateTimeKind.Utc);

    private readonly ServiceProvider services;

    private TestApp(string connection, bool withTables)
    {
        var all = new ServiceCollection().AddLogging().AddSingleton<TimeProvider>(Time).AddScoped<ICurrentUserId<Guid>>(_ => CurrentUser);
        if (withTables) Add<WithTimings>(all, connection);
        else Add<WithoutTimings>(all, connection);
        services = all.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        Writer = (TimingsWriter)services.GetRequiredService<IHostedService>();
    }

    public TestTime Time { get; } = new(Start);

    public TestUser CurrentUser { get; } = new();

    public TimingsWriter Writer { get; }

    public static async Task<TestApp> CreateAsync(bool withTables = true) => await OnAsync(await SqlServer.NewDatabaseAsync(), withTables);

    public static async Task<TestApp> OnAsync(string connection, bool withTables = true)
    {
        var app = new TestApp(connection, withTables);
        if (withTables) await app.CreateTablesAsync();
        return app;
    }

    // An app whose database is not there yet.
    public static TestApp Offline(string connection) => new(connection, withTables: true);

    public async Task CreateTablesAsync()
    {
        await using var scope = services.CreateAsyncScope();
        await using var db = await scope.ServiceProvider.GetRequiredService<OperationTimings>().OpenAsync(default);
        await db.Database.EnsureCreatedAsync();
    }

    public async Task CallAsync(string operation, double ms, string outcome = "ok", bool slow = false, string? error = null)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IOperationRecorder>()
            .RecordAsync(new OperationCall(operation, outcome, TimeSpan.FromMilliseconds(ms), slow, error));
    }

    public async Task<IReadOnlyList<OperationSummary>> SummaryAsync(DateTime? from = null)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<OperationTimings>()
            .GetSummaryAsync(from ?? DateTime.UnixEpoch, Start.AddYears(5), default);
    }

    public async Task<IReadOnlyList<OperationPeriod>> PeriodsAsync(DateTime from, DateTime to, TimeSpan step)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<OperationTimings>().GetPeriodsAsync(from, to, step, default);
    }

    public async Task<IReadOnlyList<OperationProblem>> ProblemsAsync()
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<OperationTimings>()
            .GetProblemsAsync(DateTime.UnixEpoch, Start.AddYears(5), 1000, default);
    }

    public ValueTask DisposeAsync() => services.DisposeAsync();

    private static void Add<TContext>(IServiceCollection services, string connection) where TContext : DbContext => services
        .AddDbContextFactory<TContext>(
            (sp, o) => o.UseSqlServer(connection, s => s.CommandTimeout(15)).UseExceptionProcessor().UseLynxford<Guid>(sp),
            ServiceLifetime.Scoped)
        .AddOperationTimings<TContext, Guid>();

    internal sealed class WithTimings(DbContextOptions<WithTimings> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.ApplyLynxfordTimings().ApplyLynxfordConventions();
    }

    internal sealed class WithoutTimings(DbContextOptions<WithoutTimings> options) : DbContext(options);

    internal sealed class TestTime(DateTime now) : TimeProvider
    {
        public DateTime Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    internal sealed class TestUser : ICurrentUserId<Guid>
    {
        public bool IsGone { get; set; }

        public ValueTask<Guid?> GetAsync(CancellationToken ct) =>
            IsGone ? throw new ObjectDisposedException("circuit") : ValueTask.FromResult<Guid?>(User);
    }
}
