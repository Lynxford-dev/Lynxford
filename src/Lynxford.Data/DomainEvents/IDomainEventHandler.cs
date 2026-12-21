using Microsoft.EntityFrameworkCore;

namespace Lynxford.Data;

/// <summary>Does the work that follows a <typeparamref name="TEvent"/>. Register it in DI; every handler of an event runs.</summary>
/// <typeparam name="TEvent">The event.</typeparam>
#pragma warning disable CA1711 // "domain event handler" is the name people search for; it is an interface, not a delegate
public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
#pragma warning restore CA1711
{
    /// <summary>
    /// Handles the event. <paramref name="db"/> is the context that saved it: a <see cref="DispatchAt.BeforeSave"/>
    /// handler adds its changes there and they are saved with the rest. An <see cref="DispatchAt.AfterSave"/> handler
    /// works with its own context or service, and hands work that must not be lost to a background job.
    /// </summary>
    Task HandleAsync(TEvent domainEvent, DbContext db, CancellationToken ct);
}
