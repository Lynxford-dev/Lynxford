using Hangfire;
using Lynxford.Data;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email;

// If the app stops right here, or Hangfire is away, the letter is already saved: EmailUpkeep finds it within a minute or two.
internal sealed class StartDelivery(IBackgroundJobClient jobs, LynxfordEmailOptions options) : IDomainEventHandler<EmailQueued>
{
    public Task HandleAsync(EmailQueued domainEvent, DbContext db, CancellationToken ct)
    {
        jobs.Enqueue(domainEvent.Email.Id, options);
        return Task.CompletedTask;
    }
}
