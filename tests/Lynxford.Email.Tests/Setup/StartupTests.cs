using Hangfire;
using Hangfire.Common;
using Lynxford.Data;
using Lynxford.Email.Tests.Model;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lynxford.Email.Tests.Setup;

public class StartupTests
{
    [Fact]
    public async Task A_complete_app_starts_and_gets_its_recurring_jobs()
    {
        var jobs = await StartAsync<ShopDbContext>((sp, o) => o.UseDomainEvents(sp), withTransport: true);

        Assert.Collection(jobs.Added, j => Assert.StartsWith("lynxford-emails-forgotten-", j, StringComparison.Ordinal), j => Assert.StartsWith("lynxford-emails-old-", j, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Without_a_transport_the_app_does_not_start() =>
        Assert.Contains(nameof(IEmailTransport), await RefusalAsync<ShopDbContext>((sp, o) => o.UseDomainEvents(sp), withTransport: false), StringComparison.Ordinal);

    [Fact]
    public async Task Without_the_tables_the_app_does_not_start() =>
        Assert.Contains("ApplyLynxfordEmail", await RefusalAsync<BareDbContext>((sp, o) => o.UseDomainEvents(sp), withTransport: true), StringComparison.Ordinal);

    [Fact]
    public async Task Without_domain_events_the_app_does_not_start() =>
        Assert.Contains("UseDomainEvents", await RefusalAsync<ShopDbContext>((_, _) => { }, withTransport: true), StringComparison.Ordinal);

    [Theory]
    [InlineData("Development", null)]
    [InlineData("Staging", " ")]
    public async Task Outside_of_production_the_app_does_not_start_when_letters_would_reach_real_people(string environment, string? redirect) =>
        Assert.Contains("RedirectAllTo", await RefusalAsync<ShopDbContext>(
            (sp, o) => o.UseDomainEvents(sp), withTransport: true, environment, new() { RedirectAllTo = redirect }), StringComparison.Ordinal);

    [Fact]
    public async Task Outside_of_production_it_starts_with_an_address_for_all_letters_or_with_permission()
    {
        await StartAsync<ShopDbContext>((sp, o) => o.UseDomainEvents(sp), withTransport: true, "Development", new() { RedirectAllTo = "me@example.com" });
        await StartAsync<ShopDbContext>((sp, o) => o.UseDomainEvents(sp), withTransport: true, "Development", new() { AllowRealAddresses = true });
    }

    [Fact]
    public async Task A_misspelt_address_for_all_letters_stops_the_app() =>
        Assert.Contains("not an email address", await RefusalAsync<ShopDbContext>(
            (sp, o) => o.UseDomainEvents(sp), withTransport: true, "Development", new() { RedirectAllTo = "me" }), StringComparison.Ordinal);

    [Theory]
    [InlineData("")]
    [InlineData("The Shop")]
    public async Task Without_a_sender_the_app_does_not_start(string from) =>
        Assert.Contains("From", await RefusalAsync<ShopDbContext>(
            (sp, o) => o.UseDomainEvents(sp), withTransport: true, settings: new() { From = from }), StringComparison.Ordinal);

    [Theory]
    [InlineData("Production", false, 1)]
    [InlineData("Production", true, 0)]
    [InlineData("Development", false, 0)]
    public async Task In_production_it_warns_when_the_keys_of_the_letters_have_no_place_of_their_own(string environment, bool kept, int warnings)
    {
        using var logs = new WarningCounter();
        await StartAsync<ShopDbContext>((sp, o) => o.UseDomainEvents(sp), withTransport: true, environment, new() { AllowRealAddresses = true }, s =>
        {
            s.AddLogging(l => l.AddProvider(logs));
            if (kept) s.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(Path.GetTempPath()));
        });

        Assert.Equal(warnings, logs.Count);
    }

    private static async Task<string> RefusalAsync<TContext>(
        Action<IServiceProvider, DbContextOptionsBuilder> context, bool withTransport, string environment = "Production", TestSettings? settings = null)
        where TContext : DbContext =>
        (await Assert.ThrowsAsync<InvalidOperationException>(() => StartAsync<TContext>(context, withTransport, environment, settings))).Message;

    private static async Task<RecurringJobs> StartAsync<TContext>(
        Action<IServiceProvider, DbContextOptionsBuilder> context, bool withTransport, string environment = "Production", TestSettings? settings = null,
        Action<IServiceCollection>? more = null)
        where TContext : DbContext
    {
        var jobs = new RecurringJobs();
        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = environment })
            .AddSingleton<IBackgroundJobClient, FakeJobs>()
            .AddSingleton<IRecurringJobManager>(jobs)
            .AddDbContextFactory<TContext>((sp, o) => context(sp, o.UseSqlServer("Server=nowhere")), ServiceLifetime.Scoped)
            .AddSingleton<IEmailSettings>(settings ?? new())
            .AddLynxfordEmail<TContext>(_ => { }, typeof(Receipt).Assembly);
        more?.Invoke(services);
        if (withTransport) services.AddSingleton<IEmailTransport, FakeTransport>();
        await using var app = services.BuildServiceProvider(validateScopes: true);
        await app.GetServices<IHostedService>().OfType<EmailStartup>().Single().StartAsync(CancellationToken.None);
        return jobs;
    }

    private sealed class WarningCounter : ILoggerProvider, ILogger
    {
        public int Count { get; private set; }

        public ILogger CreateLogger(string categoryName) => categoryName == typeof(EmailStartup).FullName ? this : NullLogger.Instance;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Count++;

        public void Dispose()
        {
        }
    }

    private sealed class RecurringJobs : IRecurringJobManager
    {
        public List<string> Added { get; } = [];

        public void AddOrUpdate(string recurringJobId, Job job, string cronExpression, RecurringJobOptions options) => Added.Add(recurringJobId);

        public void Trigger(string recurringJobId)
        {
        }

        public void RemoveIfExists(string recurringJobId)
        {
        }
    }
}
