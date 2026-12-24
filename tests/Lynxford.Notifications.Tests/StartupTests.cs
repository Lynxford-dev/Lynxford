using EntityFramework.Exceptions.SqlServer;
using Lynxford.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lynxford.Notifications.Tests;

public sealed class StartupTests
{
    [Fact]
    public async Task Letters_nobody_writes_stop_the_app() =>
        Assert.Contains(nameof(INoticeMailer), await StartAsync<ShopDbContext>(domainEvents: true), StringComparison.Ordinal);

    [Fact]
    public async Task A_context_without_the_tables_stops_the_app() =>
        Assert.Contains("ApplyLynxfordNotifications", await StartAsync<Bare>(domainEvents: true), StringComparison.Ordinal);

    [Fact]
    public async Task A_context_that_tells_nobody_of_a_save_stops_the_app() =>
        Assert.Contains("UseDomainEvents", await StartAsync<ShopDbContext>(domainEvents: false), StringComparison.Ordinal);

    [Fact]
    public void A_notice_without_a_name_stops_the_app()
    {
        var error = Assert.Throws<InvalidOperationException>(() => new NoticeKinds([new OnlyTypes(typeof(Nameless<int>))]));

        Assert.Contains("[Display(Name", error.Message, StringComparison.Ordinal);
        Assert.Contains("Nameless", error.Message, StringComparison.Ordinal);
    }

    // The model is enough for these checks: no database is opened.
    private static async Task<string> StartAsync<TContext>(bool domainEvents) where TContext : DbContext
    {
        await using var services = new ServiceCollection().AddLogging()
            .AddDbContextFactory<TContext>((sp, o) =>
            {
                o.UseSqlServer("Server=nowhere").UseExceptionProcessor();
                if (domainEvents) o.UseDomainEvents(sp);
            }, ServiceLifetime.Scoped)
            .AddLynxfordNotifications<TContext>(typeof(StartupTests).Assembly)
            .BuildServiceProvider();
        return (await Assert.ThrowsAsync<InvalidOperationException>(
            () => services.GetRequiredService<IHostedService>().StartAsync(default))).Message;
    }

    // Generic, so that the tests' own app does not take it for its notice.
    private sealed record Nameless<T>(string Title) : INotice;

    // An assembly with only the given types in it.
    private sealed class OnlyTypes(params Type[] types) : System.Reflection.Assembly
    {
        public override Type[] GetTypes() => types;
    }

    internal sealed class Bare(DbContextOptions<Bare> options) : DbContext(options);
}
