using System.Net.Mail;
using Hangfire;
using Lynxford.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Lynxford.Email;

// Checks at startup what would otherwise lose letters without a word, and sets up the recurring jobs.
internal sealed class EmailStartup(
    IServiceScopeFactory scopes, IRecurringJobManager jobs, LynxfordEmailOptions options, IHostEnvironment environment) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (options.RedirectAllTo is null && !options.AllowRealAddresses && !environment.IsProduction())
            throw new InvalidOperationException(
                $"This is {environment.EnvironmentName}, and its letters would go to real people: set {nameof(options.RedirectAllTo)} to your own " +
                $"address, or {nameof(options.AllowRealAddresses)} if that is what you want.");
        if (options.RedirectAllTo is { } address && !MailAddress.TryCreate(address, out _))
            throw new InvalidOperationException($"{nameof(options.RedirectAllTo)} is not an email address: \"{address}\".");

        await using var scope = scopes.CreateAsyncScope();
        if (scope.ServiceProvider.GetService<IEmailTransport>() is null)
            throw new InvalidOperationException($"Nothing sends the letters: register an {nameof(IEmailTransport)}.");

        await using var db = await scope.ServiceProvider.GetRequiredService<EmailDatabase>().OpenAsync(cancellationToken);
        if (db.Model.FindEntityType(typeof(EmailRecord)) is null)
            throw new InvalidOperationException($"{db.GetType().Name} has no tables for letters: call ApplyLynxfordEmail() in OnModelCreating.");
        var interceptors = db.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()?.Interceptors ?? [];
        if (!interceptors.Any(i => i is DomainEventDispatcher))
            throw new InvalidOperationException(
                $"{db.GetType().Name} does not dispatch domain events, so no letter would leave right after its save: " +
                "call UseLynxford<TUserId>(sp) or UseDomainEvents(sp) where the context is registered.");

        jobs.AddOrUpdate<EmailUpkeep>("lynxford-emails-forgotten", u => u.FindForgottenAsync(CancellationToken.None), Cron.Minutely);
        jobs.AddOrUpdate<EmailUpkeep>("lynxford-emails-old", u => u.DeleteOldAsync(CancellationToken.None), Cron.Daily(3));
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
