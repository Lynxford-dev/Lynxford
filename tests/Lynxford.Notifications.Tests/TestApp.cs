using EntityFramework.Exceptions.SqlServer;
using Lynxford.Data;
using Lynxford.Data.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lynxford.Notifications.Tests;

// An app's registration on a database of its own.
internal sealed class TestApp : IAsyncDisposable
{
    public static readonly Guid Ann = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid Bob = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid Eve = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private readonly ServiceProvider services;

    static TestApp() => FieldEncryption.Configure(new FieldKeys(new Dictionary<int, byte[]> { [1] = new byte[32] }, new byte[32]));

    private TestApp(string connection) => services = new ServiceCollection().AddLogging()
        .AddSingleton<TimeProvider>(Time)
        .AddSingleton<INoticeMailer>(Mailer)
        .AddDbContextFactory<ShopDbContext>(
            (sp, o) => o.UseSqlServer(connection).UseExceptionProcessor().UseDomainEvents(sp), ServiceLifetime.Scoped)
        .AddLynxfordNotifications<ShopDbContext>(typeof(TestApp).Assembly)
        .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

    public TestTime Time { get; } = new();

    public FakeMailer Mailer { get; } = new();

    public LiveSignals Signals => services.GetRequiredService<LiveSignals>();

    public NoticeUpkeep Upkeep => (NoticeUpkeep)services.GetRequiredService<IHostedService>();

    public static async Task<TestApp> CreateAsync()
    {
        var app = new TestApp(await SqlServer.NewDatabaseAsync());
        await app.DoAsync<IDbContextFactory<ShopDbContext>>(async f =>
        {
            await using var db = await f.CreateDbContextAsync();
            await db.Database.EnsureCreatedAsync();
        });
        return app;
    }

    // Each call in a scope of its own, as an operation has.
    public async Task<T> AskAsync<TService, T>(Func<TService, Task<T>> ask) where TService : notnull
    {
        await using var scope = services.CreateAsyncScope();
        return await ask(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public Task DoAsync<TService>(Func<TService, Task> act) where TService : notnull =>
        AskAsync<TService, bool>(async s =>
        {
            await act(s);
            return true;
        });

    public Task SendAsync(INotice notice, params Guid[] to) => DoAsync<INoticeSender>(s => s.SendAsync(notice, to));

    public Task SendForAllAsync(INotice notice, params Guid[] to) => DoAsync<INoticeSender>(s => s.SendAsync(notice, to, oneForAll: true));

    public Task<IReadOnlyList<NoticeItem>> FeedAsync(Guid user, string? scope = null, bool unreadOnly = false, int take = 100) =>
        AskAsync<INoticeFeed, IReadOnlyList<NoticeItem>>(f => f.GetAsync(user, scope, unreadOnly, take, default));

    public Task<NoticeCounts> CountAsync(Guid user) => AskAsync<INoticeFeed, NoticeCounts>(f => f.CountAsync(user, null, default));

    public async Task ReadNewestAsync(Guid user)
    {
        var id = (await FeedAsync(user))[0].Id;
        await DoAsync<INoticeFeed>(f => f.ReadAsync(user, id, default));
    }

    public Task<Result> ChooseAsync(Guid user, string kind, NoticeChannel channel, bool enabled) =>
        AskAsync<INoticeChoices, Result>(c => c.SetAsync(user, kind, channel, enabled, default));

    public ValueTask DisposeAsync() => services.DisposeAsync();

    internal sealed class TestTime : TimeProvider
    {
        public DateTime Now { get; set; } = new(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
