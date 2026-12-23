using EntityFramework.Exceptions.SqlServer;
using Hangfire;
using Lynxford.Data;
using Lynxford.Data.Tests;
using Lynxford.Email.Tests.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Email.Tests;

// An app's services as Program.cs would register them, on a fresh SQL Server database, with a mail service and a job queue
// the test holds in its hands.
internal sealed class TestApp : IAsyncDisposable
{
    private readonly ServiceProvider services;

    private TestApp(ServiceProvider services, FixedTime time, FakeTransport mail, FakeJobs jobs) =>
        (this.services, Time, Mail, Jobs) = (services, time, mail, jobs);

    public FixedTime Time { get; }

    public FakeTransport Mail { get; }

    public FakeJobs Jobs { get; }

    public static async Task<TestApp> CreateAsync(Action<LynxfordEmailOptions>? configure = null)
    {
        var connectionString = await SqlServer.NewDatabaseAsync();
        var (time, mail, jobs) = (new FixedTime(), new FakeTransport(), new FakeJobs());
        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<TimeProvider>(time)
            .AddSingleton<IEmailTransport>(mail)
            .AddSingleton<IBackgroundJobClient>(jobs)
            .AddDbContextFactory<ShopDbContext>((sp, o) =>
                o.UseSqlServer(connectionString).UseExceptionProcessor().UseDomainEvents(sp), ServiceLifetime.Scoped)
            .AddLynxfordEmail<ShopDbContext>(o =>
            {
                o.From = new("shop@example.com", "The Shop");
                configure?.Invoke(o);
            }, typeof(TestApp).Assembly);
        var created = new TestApp(services.BuildServiceProvider(validateScopes: true), time, mail, jobs);
        await created.DoAsync<IDbContextFactory<ShopDbContext>>(async f =>
        {
            await using var db = await f.CreateDbContextAsync();
            await db.Database.EnsureCreatedAsync();
        });
        return created;
    }

    // One request, or one job: a scope of its own.
    public async Task<T> AskAsync<TService, T>(Func<TService, Task<T>> ask) where TService : notnull
    {
        await using var scope = services.CreateAsyncScope();
        return await ask(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public async Task DoAsync<TService>(Func<TService, Task> act) where TService : notnull
    {
        await using var scope = services.CreateAsyncScope();
        await act(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public Task<Result<Guid>> SendAsync(string address, ILetter letter) => AskAsync<ILetterSender, Result<Guid>>(s => s.SendAsync(address, letter));

    // What Hangfire would do now with everything in its queue.
    public async Task RunJobsAsync()
    {
        var due = Jobs.Queue.ToList();
        Jobs.Queue.Clear();
        foreach (var (email, _) in due)
            await DoAsync<EmailDelivery>(d => d.RunAsync(email, CancellationToken.None));
    }

    public async Task<EmailDetails> ReadAsync(Guid id) => (await AskAsync<IEmailJournal, Result<EmailDetails>>(j => j.GetAsync(id))).Value!;

    public ValueTask DisposeAsync() => services.DisposeAsync();
}
