using System.Diagnostics.CodeAnalysis;
using Lynxford.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Lynxford.Notifications;

// Checks at startup what would otherwise lose notices without a word, and deletes the old ones every few hours.
internal sealed partial class NoticeUpkeep(
    IServiceScopeFactory scopes, NoticeKinds kinds, LynxfordNotificationsOptions options, TimeProvider time, ILogger<NoticeUpkeep> logger) : BackgroundService
{
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        await using var db = await scope.ServiceProvider.GetRequiredService<NoticeDatabase>().OpenAsync(cancellationToken);
        if (db.Model.FindEntityType(typeof(NoticeRecord)) is null)
            throw new InvalidOperationException($"{db.GetType().Name} has no tables for notices: call ApplyLynxfordNotifications() in OnModelCreating.");
        var interceptors = db.GetService<IDbContextOptions>().FindExtension<CoreOptionsExtension>()?.Interceptors ?? [];
        if (!interceptors.Any(i => i is DomainEventDispatcher))
            throw new InvalidOperationException(
                $"{db.GetType().Name} does not dispatch domain events, so no page would learn of a new notice: " +
                "call UseLynxford<TUserId>(sp) or UseDomainEvents(sp) where the context is registered.");
        if (kinds.All.FirstOrDefault(k => k.Rules.Email != NoticeEmail.Never) is { } mailed && !scope.ServiceProvider.GetServices<INoticeMailer>().Any())
            throw new InvalidOperationException($"{mailed.Name} is also sent as a letter, and nobody writes it: register an {nameof(INoticeMailer)}.");
        await base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(6), time);
        try
        {
            do await DeleteOldAsync(stoppingToken);
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // The app is stopping.
        }
    }

    [SuppressMessage("Design", "CA1031", Justification = "An exception escaping a background service stops the whole app; it is logged, and the next round tries again.")]
    internal async Task DeleteOldAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow().UtcDateTime;
        if (options.KeepFor >= now - DateTime.UnixEpoch) return;
        var old = now - options.KeepFor;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await using var db = await scope.ServiceProvider.GetRequiredService<NoticeDatabase>().OpenAsync(ct);
            await db.Set<NoticeRecord>().Where(n => n.SentAt < old).ExecuteDeleteAsync(ct);
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            LogNotDeleted(e);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Old notices were not deleted; the next try is in a few hours")]
    private partial void LogNotDeleted(Exception exception);
}
