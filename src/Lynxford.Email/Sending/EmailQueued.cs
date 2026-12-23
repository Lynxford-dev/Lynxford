using Lynxford.Data;

namespace Lynxford.Email;

// Raised by a new letter and dispatched once it is committed: a rolled back letter never reaches the job queue.
internal sealed record EmailQueued(EmailRecord Email) : IDomainEvent;
