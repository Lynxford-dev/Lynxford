using EntityFramework.Exceptions.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Data;

/// <summary>Turns Lynxford on for a DbContext.</summary>
public static class DbContextOptionsBuilderExtensions
{
    /// <summary>
    /// Adds soft delete, audit stamps, domain event dispatch and the query guard (encrypted columns, soft-deleted bulk
    /// deletes). Domain event handlers come from <paramref name="services"/>. Takes
    /// <see cref="ICurrentUserId{TUserId}"/> from <paramref name="services"/> and throws when it is not registered;
    /// <see cref="TimeProvider"/> is optional. Call <c>UseExceptionProcessor()</c> first, or it throws. The current user is scoped, so register the factory as scoped too:
    /// <c>AddDbContextFactory&lt;T&gt;((sp, o) => o.UseLynxford&lt;Guid&gt;(sp), ServiceLifetime.Scoped)</c>. A singleton or pooled factory throws: it would keep one user for every scope.
    /// </summary>
    public static DbContextOptionsBuilder UseLynxford<TUserId>(this DbContextOptionsBuilder options, IServiceProvider services)
        where TUserId : struct
    {
        ArgumentNullException.ThrowIfNull(options);
        // Without it a taken unique value escapes SaveAsync as a DbUpdateException — in Blazor Server, a dead circuit.
        var interceptors = options.Options.FindExtension<CoreOptionsExtension>()?.Interceptors ?? [];
        if (!interceptors.Any(i => IsExceptionProcessor(i.GetType())))
            throw new InvalidOperationException(
                "Call UseExceptionProcessor() (EntityFrameworkCore.Exceptions for your database) before UseLynxford: " +
                "SaveAsync needs it to tell a taken unique value from a bug.");

        // The root provider is its own scope factory; a scope is not. Root means singleton or pooled options:
        // one current user for everyone, and every audit stamp silently wrong.
        if (ReferenceEquals(services.GetService<IServiceScopeFactory>(), services))
            throw new InvalidOperationException(
                "UseLynxford got the root service provider: the factory is a singleton or pooled, so every user " +
                "would share one current user. Register it with ServiceLifetime.Scoped and without pooling.");

        var currentUser = services.GetRequiredService<ICurrentUserId<TUserId>>();
        var time = services.GetService<TimeProvider>() ?? TimeProvider.System;
        // Domain events first: what a BeforeSave handler adds is then soft-deleted and stamped like everything else.
        return options.AddInterceptors(
            new DomainEventDispatcher(services), new AuditInterceptor<TUserId>(currentUser, time), QueryGuard.Instance);
    }

    private static bool IsExceptionProcessor(Type? type)
    {
        for (; type is not null; type = type.BaseType)
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ExceptionProcessorInterceptor<>))
                return true;
        return false;
    }
}
