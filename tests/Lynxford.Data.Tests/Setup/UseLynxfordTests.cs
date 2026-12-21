using EntityFramework.Exceptions.Sqlite;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Lynxford.Data.Tests.Model;

namespace Lynxford.Data.Tests;

// UseLynxford as an app calls it: through a real service collection, one scope per circuit or request.
public sealed class UseLynxfordTests : IAsyncDisposable
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public UseLynxfordTests() => connection.Open();

    public ValueTask DisposeAsync() => connection.DisposeAsync();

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
            options.UseSqlite(connection).UseExceptionProcessor().UseLynxford<Guid>(sp));
        await using var services = collection.BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();

        Assert.Throws<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<IDbContextFactory<TestDbContext>>().CreateDbContext());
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
            options.UseSqlite(connection);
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
