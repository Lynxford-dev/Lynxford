using EntityFramework.Exceptions.SqlServer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Lynxford.Data.Tests.Model;

namespace Lynxford.Data.Tests;

// UseLynxford as an app calls it: through a real service collection, one scope per circuit or request.
public sealed class UseLynxfordTests : IAsyncLifetime
{
    private string connectionString = "";

    public async Task InitializeAsync() => connectionString = await SqlServer.NewDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Contexts_from_many_scopes_save_without_piling_up_EF_service_providers()
    {
        await using var services = Services<Guid>(registerUser: true);

        for (var i = 0; i < 25; i++)
        {
            await using var scope = services.CreateAsyncScope();
            await using var db = await scope.ServiceProvider
                .GetRequiredService<IDbContextFactory<TestDbContext>>().CreateDbContextAsync();
            if (i == 0)
                await db.Database.EnsureCreatedAsync();
            db.Tags.Add(new Tag { Name = $"Tag {i}" });
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Everything_in_one_scope_shares_the_context_registered_by_the_factory()
    {
        await using var services = Services<Guid>(registerUser: true);
        await using var scope = services.CreateAsyncScope();
        await using var other = services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<TestDbContext>();

        Assert.Same(db, scope.ServiceProvider.GetRequiredService<TestDbContext>());
        Assert.NotSame(db, other.ServiceProvider.GetRequiredService<TestDbContext>());
    }

    [Fact]
    public async Task A_missing_current_user_fails_when_the_context_is_made()
    {
        await using var services = Services<Guid>(registerUser: false);
        await using var scope = services.CreateAsyncScope();

        Assert.Throws<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<IDbContextFactory<TestDbContext>>().CreateDbContext());
    }

    [Fact]
    public async Task An_entity_with_another_user_id_type_fails_the_save()
    {
        await using var services = Services<int>(registerUser: true);
        await using var scope = services.CreateAsyncScope();
        await using var db = await scope.ServiceProvider
            .GetRequiredService<IDbContextFactory<TestDbContext>>().CreateDbContextAsync();
        await db.Database.EnsureCreatedAsync();

        db.Notes.Add(new Note());

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task A_missing_exception_processor_fails_when_the_context_is_made()
    {
        await using var services = Services<Guid>(registerUser: true, exceptionProcessor: false);
        await using var scope = services.CreateAsyncScope();

        Assert.Throws<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<IDbContextFactory<TestDbContext>>().CreateDbContext());
    }

    [Fact]
    public async Task A_singleton_factory_fails_when_the_context_is_made()
    {
        await using var services = Services<Guid>(registerUser: true, lifetime: ServiceLifetime.Singleton);
        await using var scope = services.CreateAsyncScope();

        Assert.Throws<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<IDbContextFactory<TestDbContext>>().CreateDbContext());
    }

    [Fact]
    public async Task A_pooled_factory_fails_when_the_context_is_made()
    {
        var collection = new ServiceCollection();
        collection.AddScoped<ICurrentUserId<Guid>, Nobody<Guid>>();
        collection.AddPooledDbContextFactory<TestDbContext>((sp, options) =>
            options.UseSqlServer(connectionString).UseExceptionProcessor().UseLynxford<Guid>(sp));
        await using var services = collection.BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();

        Assert.Throws<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<IDbContextFactory<TestDbContext>>().CreateDbContext());
    }

    [Fact]
    public async Task Domain_events_alone_reach_the_scopes_handlers()
    {
        await using var services = new ServiceCollection()
            .AddScoped<Heard>()
            .AddScoped<IDomainEventHandler<Pinged>>(sp => sp.GetRequiredService<Heard>())
            .AddDbContextFactory<TestDbContext>((sp, o) => o.UseSqlServer(connectionString).UseDomainEvents(sp), ServiceLifetime.Scoped)
            .BuildServiceProvider(validateScopes: true);
        await using var scope = services.CreateAsyncScope();
        await using var db = scope.ServiceProvider.GetRequiredService<TestDbContext>();
        await db.Database.EnsureCreatedAsync();
        var note = new Note { Text = "First", Address = new Address { City = "Kyiv" } };
        note.DomainEvents.Add(new Pinged());
        db.Notes.Add(note);

        await db.SaveChangesAsync();

        Assert.Equal(1, scope.ServiceProvider.GetRequiredService<Heard>().Times);
    }

    [Fact]
    public async Task Domain_events_alone_refuse_a_singleton_factory()
    {
        await using var services = new ServiceCollection()
            .AddDbContextFactory<TestDbContext>((sp, o) => o.UseSqlServer(connectionString).UseDomainEvents(sp))
            .BuildServiceProvider();

        Assert.Throws<InvalidOperationException>(() => services.GetRequiredService<IDbContextFactory<TestDbContext>>());
    }

    private sealed record Pinged : IDomainEvent;

    private sealed class Heard : IDomainEventHandler<Pinged>
    {
        public int Times { get; private set; }

        public Task HandleAsync(Pinged domainEvent, DbContext db, CancellationToken ct)
        {
            Times++;
            return Task.CompletedTask;
        }
    }

    private ServiceProvider Services<TUserId>(
        bool registerUser, bool exceptionProcessor = true, ServiceLifetime lifetime = ServiceLifetime.Scoped)
        where TUserId : struct
    {
        var services = new ServiceCollection();
        if (registerUser)
            services.AddScoped<ICurrentUserId<TUserId>, Nobody<TUserId>>();
        services.AddDbContextFactory<TestDbContext>((sp, options) =>
        {
            options.UseSqlServer(connectionString);
            if (exceptionProcessor)
                options.UseExceptionProcessor();
            options.UseLynxford<TUserId>(sp);
        }, lifetime);
        return services.BuildServiceProvider();
    }

    private sealed class Nobody<TUserId> : ICurrentUserId<TUserId> where TUserId : struct
    {
        public ValueTask<TUserId?> GetAsync(CancellationToken ct) => ValueTask.FromResult<TUserId?>(null);
    }
}
