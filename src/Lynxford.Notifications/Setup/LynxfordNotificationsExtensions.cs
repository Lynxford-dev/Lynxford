using System.Reflection;
using Lynxford.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lynxford.Notifications;

/// <summary>Turns the notices on.</summary>
public static class LynxfordNotificationsExtensions
{
    /// <summary>
    /// Registers <see cref="INoticeSender"/>, <see cref="INoticeFeed"/>, <see cref="INoticeChoices"/> and <see cref="LiveSignals"/>. The app
    /// also needs <c>ApplyLynxfordNotifications</c> in the model, <c>UseLynxford</c> or <c>UseDomainEvents</c> on the context and, for
    /// letters, an <see cref="INoticeMailer"/>; what is missing stops the app at startup.
    /// </summary>
    /// <typeparam name="TContext">The context that holds the notices, registered with <c>AddDbContextFactory</c>.</typeparam>
    /// <param name="services">The services.</param>
    /// <param name="configure">How long they are kept.</param>
    /// <param name="assemblies">Where the app's <see cref="INotice"/> classes are.</param>
    public static IServiceCollection AddLynxfordNotifications<TContext>(
        this IServiceCollection services, Action<LynxfordNotificationsOptions> configure, params Assembly[] assemblies) where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(configure);
        var options = new LynxfordNotificationsOptions();
        configure(options);

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(options);
        services.AddSingleton(new NoticeKinds(assemblies));
        services.AddSingleton<LiveSignals>();
        services.AddScoped<NoticeDatabase, NoticeDatabase<TContext>>();
        services.AddScoped<INoticeSender, NoticeSender>();
        services.AddScoped<INoticeFeed, NoticeFeed>();
        services.AddScoped<INoticeChoices, NoticeChoices>();
        services.AddScoped<IDomainEventHandler<NoticeSent>, AfterNoticeSent>();
        services.AddHostedService<NoticeUpkeep>();
        return services;
    }

    /// <inheritdoc cref="AddLynxfordNotifications{TContext}(IServiceCollection, Action{LynxfordNotificationsOptions}, Assembly[])"/>
    public static IServiceCollection AddLynxfordNotifications<TContext>(this IServiceCollection services, params Assembly[] assemblies)
        where TContext : DbContext => services.AddLynxfordNotifications<TContext>(_ => { }, assemblies);
}
