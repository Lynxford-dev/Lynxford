# 0051. A slow read is remembered in memory, and the handler asks for it

Status: Accepted

## Context

The first real need: expanding a row reads a slow government service live. Every expand waits seconds, reopening the same
row asks again, and all calls share one request pace, so they slow the nightly sync too. The data changes when that sync
runs. The answers are personal data.

## Decision

`OperationCache`, a singleton in Lynxford.Operations, asked by the handler:

```csharp
public async ValueTask<Result<Page>> Handle(GetPayments request, CancellationToken ct) =>
    await cache.GetOrLoadAsync(request, CacheGroups.Tax(request.ClientId), TimeSpan.FromHours(24), ct => AskAsync(request, ct), ct);

cache.Drop(CacheGroups.Tax(clientId));   // the sync, after its save; or a user's "Refresh"
cache.DropAll();                         // an administrator's button
```

- **In the handler, not a pipeline step.** The handler runs after the permission and access steps, so nobody reads an
  answer they may not see. A step placed one line too early would skip those checks and nothing would tell.
- **The key is the operation itself.** Records compare by value, so every argument counts and nobody forgets the page number.
- **Only a success is remembered.** A service that was down for a second is asked again.
- **Forgotten by group, or when the lifetime ends.** An answer that was still loading during a drop is given but not kept: it may
  be older than the change.
- **In this server's memory only**, 10 000 answers at most. Nothing personal is written anywhere.
- The operation's span says `operation.cached`, so a tracing receiver shows whether a cache pays.

## Rejected

- **`HybridCache`.** Its key is a string built by hand, which is how an argument gets forgotten. It remembers whatever the call
  returns, a failed `Result` too, and it serializes answers, which `Result` does not support. *Wins when* the app runs on
  several servers: they share answers through Redis.
- **A pipeline step switched on by an interface.** Shorter in the operation, but safe only in the right place in the list.
  *Wins when* many reads are cached whole and the order is checked at startup.
- **Caching reads of our own database.** Nothing measured says they are slow, and every write would have to know what to
  drop. *Wins when* the timings name such a query and an index does not help.
- **One call for two people who ask at the same moment.** Whose cancellation counts, and whose failure, makes it far longer.
  *Wins when* the same answer is asked for many times a second.

## Consequences

- Cache only what does not depend on who asks: everyone with an equal request gets one answer. Checked by review.
- An answer is shared, so it is never changed: immutable records.
- A list inside the request compares by reference, so such a request is never found. Safe, but useless.
- A restart empties the cache. With two servers, a drop reaches only its own.

## Sources

- https://learn.microsoft.com/aspnet/core/performance/caching/memory
- https://learn.microsoft.com/aspnet/core/performance/caching/hybrid
