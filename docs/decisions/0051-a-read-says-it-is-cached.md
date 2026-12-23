# 0051. Nothing is cached unless the read operation says so

Status: Accepted

## Context

The first real need: expanding a row reads a slow government service live. Every expand waits seconds, and reopening the same
row asks again. The answers are one client's data: another company may never see them. After a sync, or when a user asks, they
must be forgotten at once.

## Decision

`ICached` on the read operation, beside its permission. The handler knows nothing of it:

```csharp
public sealed record GetPayments(Guid ClientId, int Year, int Page) : IReadOperation<Result<Page>>, IClientScoped, ICached
{
    public static string Permission => "Tax.View";
    public static TimeSpan CacheFor => TimeSpan.FromHours(1);
```

```csharp
cache.Drop<GetPayments>();                              // the operation, every client
cache.Drop<GetPayments>(r => r.ClientId == clientId);   // one client: a "Refresh" button
cache.Drop<IClientScoped>(r => r.ClientId == clientId); // everything remembered about the client
cache.DropAll();
```

- **Off by default.** A read without `ICached` is never cached, and each one that has it says for how long.
- **The cache is the last step before the handler**, so the caller's access is checked every time. `AddOperationCache` is called
  after every other step; a step registered behind it stops the app at startup.
- **The key is the operation itself.** Records compare by value, so every argument counts: another client is another answer.
- **Dropped by type and by the request's own properties**, no names of groups to keep in step.
- **Only a success is remembered.** An answer that was still loading during a drop is given but not kept: it may be older than
  the change.
- **In this server's memory only**, 10 000 answers at most. Nothing personal is written anywhere.

## Rejected

- **The handler asks the cache itself.** The order of steps cannot go wrong, but the handler fills with keys, lifetimes and a
  lambda. The check at startup gives the same safety. *Wins when* only a part of an answer is worth remembering.
- **Group names or tags** (`$"tax:{id}"`). Two places have to spell them the same way.
- **`HybridCache`.** Its key is a string built by hand, which is how an argument gets forgotten. It remembers a failed `Result`
  too, and it serializes answers, which `Result` does not support. *Wins when* the app runs on several servers.
- **Caching reads of our own database.** Nothing measured says they are slow, and every write would have to know what to
  drop. *Wins when* the timings ([0050](0050-timings-are-kept-logs-leave.md)) name such a query and an index does not help.
- **One call for two people who ask at the same moment.** Whose cancellation counts, and whose failure, makes it far longer.
  *Wins when* the same answer is asked for many times a second.

## Consequences

- Cache only what does not depend on who asks: everyone allowed to send an equal request gets one answer. Checked by review.
- An answer is shared, so it is never changed: immutable records.
- A list inside the request compares by reference, so such a request is never found. Safe, but useless.
- A drop looks through all remembered requests: nothing for thousands, not for millions.
- A restart empties the cache. With two servers, a drop reaches only its own.

## Sources

- https://learn.microsoft.com/aspnet/core/performance/caching/memory
- https://learn.microsoft.com/aspnet/core/performance/caching/hybrid
