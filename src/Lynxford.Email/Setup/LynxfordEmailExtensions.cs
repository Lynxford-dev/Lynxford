using System.Reflection;
using Lynxford.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lynxford.Email;

/// <summary>Turns the letters on.</summary>
public static class LynxfordEmailExtensions
{
    /// <summary>
    /// Registers <see cref="ILetterSender"/>, <see cref="ILetterCatalog"/> and <see cref="IEmailJournal"/>. The app also needs
    /// Hangfire (<c>AddHangfire</c>, <c>AddHangfireServer</c>), its own <see cref="IEmailTransport"/> and <see cref="IEmailSettings"/>, <c>ApplyLynxfordEmail</c> in the
    /// model and <c>UseLynxford</c> or <c>UseDomainEvents</c> on the context; what is missing stops the app at startup.
    /// </summary>
    /// <typeparam name="TContext">The context that holds the letters, registered with <c>AddDbContextFactory</c>.</typeparam>
    /// <param name="services">The services.</param>
    /// <param name="configure">How they look, how long they are kept and retried.</param>
    /// <param name="assemblies">Where the letters and their views are.</param>
    public static IServiceCollection AddLynxfordEmail<TContext>(
        this IServiceCollection services, Action<LynxfordEmailOptions> configure, params Assembly[] assemblies) where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(configure);
        var options = new LynxfordEmailOptions();
        configure(options);
        if (options.RetryDelays.Any(d => d < TimeSpan.Zero))
            throw new InvalidOperationException($"{nameof(LynxfordEmailOptions.RetryDelays)} cannot be negative.");

        services.AddDataProtection();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(options);
        services.AddSingleton<EmailAddresses>();
        services.AddSingleton(new LetterRegistry(assemblies));
        services.AddSingleton<EmailSeal>();
        services.AddScoped<EmailDatabase, EmailDatabase<TContext>>();
        services.AddScoped<PictureStore>();
        services.AddScoped<LetterRenderer>();
        services.AddSingleton<LettersBeingSaved>();
        services.AddScoped<LetterSender>();
        services.AddScoped<ILetterSender>(s => s.GetRequiredService<LetterSender>());
        services.AddScoped<ILetterCatalog, LetterCatalog>();
        services.AddScoped<IEmailJournal, EmailJournal>();
        services.AddScoped<IDomainEventHandler<EmailQueued>, StartDelivery>();
        services.AddScoped<EmailDelivery>();
        services.AddScoped<EmailUpkeep>();
        services.AddHostedService<EmailStartup>();
        return services;
    }
}
