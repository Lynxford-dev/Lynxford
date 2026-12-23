using EntityFramework.Exceptions.SqlServer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Lynxford.Data.Tests.Encryption;
using Lynxford.Data.Tests.Model;

namespace Lynxford.Data.Tests;

// A fresh SQL Server database for one test, on the shared server. It is not dropped: it goes with the container.
internal sealed class TestDatabase : IDbContextFactory<TestDbContext>, IAsyncDisposable
{
    private readonly DbContextOptions<TestDbContext> options;

    // Encrypted columns need keys before the first query; every test uses the same ones.
    static TestDatabase() => FieldEncryption.Configure(TestKeys.Create(1));

    private TestDatabase(string connectionString, ICurrentUserId<Guid> user, IServiceProvider? services)
    {
        options = new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlServer(connectionString)
            .UseExceptionProcessor()
            .AddInterceptors(
                new DomainEventDispatcher(services ?? new ServiceCollection().BuildServiceProvider()),
                new AuditInterceptor<Guid>(user, Time), QueryGuard.Instance)
            .Options;
    }

    public FixedTime Time { get; } = new(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero));

    // services: where domain event handlers come from; none by default.
    public static Task<TestDatabase> CreateAsync(Guid? userId, IServiceProvider? services = null) =>
        CreateAsync(new FixedUser(userId), services);

    public static async Task<TestDatabase> CreateAsync(ICurrentUserId<Guid> user, IServiceProvider? services = null)
    {
        var database = new TestDatabase(await SqlServer.NewDatabaseAsync(), user, services);
        await using var db = database.CreateDbContext();
        await db.Database.EnsureCreatedAsync();
        return database;
    }

    public TestDbContext CreateDbContext() => new(options);

    public async Task<Note> AddNoteAsync(string text = "First")
    {
        var note = new Note { Text = text, Address = new Address { City = "Kyiv" } };
        await using var db = CreateDbContext();
        db.Notes.Add(note);
        await db.SaveChangesAsync();
        return note;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    internal sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class FixedUser(Guid? userId) : ICurrentUserId<Guid>
    {
        public ValueTask<Guid?> GetAsync(CancellationToken ct) => ValueTask.FromResult(userId);
    }
}
