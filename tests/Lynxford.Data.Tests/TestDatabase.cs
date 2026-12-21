using EntityFramework.Exceptions.Sqlite;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Lynxford.Data.Tests.Encryption;
using Lynxford.Data.Tests.Model;

namespace Lynxford.Data.Tests;

// A real SQLite database in memory: lives as long as its open connection, so every test gets a fresh one.
internal sealed class TestDatabase : IDbContextFactory<TestDbContext>, IAsyncDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");
    private readonly DbContextOptions<TestDbContext> options;

    // Encrypted columns need keys before the first query; every test uses the same ones.
    static TestDatabase() => FieldEncryption.Configure(TestKeys.Create(1));

    private TestDatabase(Guid? userId, IServiceProvider? services)
    {
        connection.Open();
        options = new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite(connection)
            .UseExceptionProcessor()
            .AddInterceptors(
                new DomainEventDispatcher(services ?? new ServiceCollection().BuildServiceProvider()),
                new AuditInterceptor<Guid>(new FixedUser(userId), Time), QueryGuard.Instance)
            .Options;
    }

    public FixedTime Time { get; } = new(new DateTimeOffset(2026, 1, 1, 9, 0, 0, TimeSpan.Zero));

    // services: where domain event handlers come from; none by default.
    public static async Task<TestDatabase> CreateAsync(Guid? userId, IServiceProvider? services = null)
    {
        var database = new TestDatabase(userId, services);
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

    public ValueTask DisposeAsync() => connection.DisposeAsync();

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
