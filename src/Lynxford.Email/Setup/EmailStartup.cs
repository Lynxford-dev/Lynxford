using Hangfire;
using Lynxford.Data;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Lynxford.Email;

// Checks at startup what would otherwise lose letters without a word, and sets up the recurring jobs.
internal sealed partial class EmailStartup(
    IServiceScopeFactory scopes, IRecurringJobManager jobs, IHostEnvironment environment,
    IOptions<KeyManagementOptions> keys, ILogger<EmailStartup> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        // Asked for here, not in the constructor: the app's own check of its settings comes first and names them all.
        var settings = scope.ServiceProvider.GetService<IEmailSettings>()
            ?? throw new InvalidOperationException($"Nobody says who the letters are from: the app's settings class must implement {nameof(IEmailSettings)}.");
        var addresses = scope.ServiceProvider.GetRequiredService<EmailAddresses>();
        if (addresses.RedirectAllTo is null && !settings.AllowRealAddresses && !environment.IsProduction())
            throw new InvalidOperationException(
                $"This is {environment.EnvironmentName}, and its letters would go to real people: set {nameof(settings.RedirectAllTo)} to your own " +
                $"address, or {nameof(settings.AllowRealAddresses)} if that is what you want.");

        // A server started without the name of its environment counts as production: here is where it can be seen.
        LogWhere(logger, environment.EnvironmentName, addresses.RedirectAllTo is null ? "to the people they are for" : "to one address, RedirectAllTo");

        if (scope.ServiceProvider.GetService<IEmailTransport>() is null)
            throw new InvalidOperationException($"Nothing sends the letters: register an {nameof(IEmailTransport)}.");

        // Only a warning: on one server with a lasting profile the default place is good enough.
        if (environment.IsProduction() && keys.Value.XmlRepository is null) LogKeys(logger);

        await using var db = await scope.ServiceProvider.GetRequiredService<EmailDatabase>().OpenAsync(cancellationToken);
        if (db.Model.FindEntityType(typeof(EmailRecord)) is null)
            throw new InvalidOperationException($"{db.GetType().Name} has no tables for letters: call ApplyLynxfordEmail() in OnModelCreating.");
        var interceptors = db.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()?.Interceptors ?? [];
        if (!interceptors.Any(i => i is DomainEventDispatcher))
            throw new InvalidOperationException(
                $"{db.GetType().Name} does not dispatch domain events, so no letter would leave right after its save: " +
                "call UseLynxford<TUserId>(sp) or UseDomainEvents(sp) where the context is registered.");

        // With the name of the app: two of them on one Hangfire storage would take each other's job away.
        jobs.AddOrUpdate<EmailUpkeep>($"lynxford-emails-forgotten-{environment.ApplicationName}", u => u.FindForgottenAsync(CancellationToken.None), Cron.Minutely);
        jobs.AddOrUpdate<EmailUpkeep>($"lynxford-emails-old-{environment.ApplicationName}", u => u.DeleteOldAsync(CancellationToken.None), Cron.Daily(3));
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(LogLevel.Information, "This is {Environment}: letters go {Where}.")]
    private static partial void LogWhere(ILogger logger, string environment, string where);

    [LoggerMessage(LogLevel.Warning, "The letters are sealed with Data Protection keys, and nothing says where those are kept. In a container, or on " +
        "several servers, the letters in the queue and in the journal can then not be opened: call AddDataProtection().PersistKeysTo…().")]
    private static partial void LogKeys(ILogger logger);
}
