# Nothing is cached unless the read operation says so

The need: a row that expands reads a slow government service, seconds each time. The answers belong to one client.

## Decision

- **`ICached` on the read**, with how long (`CacheFor`). The handler knows nothing of it.
- **The cache is the last step before the handler**, so access is checked every time. `AddOperationCache` is called last, or the app does not start.
- **The key is the operation itself**: a record, so every argument counts.
- **Dropped by type and by the request's own properties**: `cache.Drop<IClientScoped>(r => r.ClientId == id)`. No names of groups to spell twice.
- **Only a success is remembered.** An answer still loading during a drop is given, not kept.
- **In this server's memory**, 10 000 answers at most.

## Rejected

- **The handler asks the cache.** It fills with keys and lifetimes. *Wins when* only a part of an answer is worth keeping.
- **`HybridCache`.** A key built by hand, which is how an argument is forgotten; it keeps failures and serializes. *Wins when* there are several servers.
- **Caching reads of our own database.** *Wins when* the [timings](timings.md) name such a query and an index does not help.
- **One call for two people who ask at once.** *Wins when* the same answer is asked for many times a second.

## Worth knowing

- Everyone allowed to send an equal request gets one answer: cache only what does not depend on who asks. Checked by review.
- An answer is shared, so it is an immutable record. A list in the request makes it never found: safe, but useless.
- With two servers a drop reaches only its own.

Source: [caching in memory](https://learn.microsoft.com/aspnet/core/performance/caching/memory).
