using Microsoft.EntityFrameworkCore;
using Lynxford.Data;

namespace Lynxford.Conventions.Tests.Samples.Pipeline;

internal sealed record OrderPlaced(Guid OrderId) : IDomainEvent;

// Raised, but nobody handles it: EveryDomainEventHasAHandler must name it.
internal sealed record OrderLost(Guid OrderId) : IDomainEvent;

internal sealed class SendReceipt : IDomainEventHandler<OrderPlaced>
{
    public Task HandleAsync(OrderPlaced domainEvent, DbContext db, CancellationToken ct) => Task.CompletedTask;
}
