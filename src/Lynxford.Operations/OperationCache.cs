using Microsoft.Extensions.Caching.Memory;

namespace Lynxford.Operations;

/// <summary>
/// The remembered answers of <see cref="ICached"/> reads, in this server's memory. Inject it to forget them when the data
/// has changed, after the change is saved, or when a user asks for fresh data.
/// </summary>
public sealed class OperationCache : IDisposable
{
    // The key is the operation itself, every argument included. Counts answers, not bytes: enough while they are small.
    private readonly MemoryCache answers = new(new MemoryCacheOptions { SizeLimit = 10_000 });

    private int drops;

    internal int Drops => Volatile.Read(ref drops);

    /// <summary>
    /// Forgets every answer of an operation, whoever it is about: <c>cache.Drop&lt;GetPayments&gt;()</c>. An interface
    /// covers every operation that has it.
    /// </summary>
    public void Drop<TOperation>() => Drop<TOperation>(_ => true);

    /// <summary>
    /// Forgets the answers to the requests that match: <c>cache.Drop&lt;GetPayments&gt;(r => r.ClientId == id)</c>, or
    /// <c>cache.Drop&lt;IClientScoped&gt;(r => r.ClientId == id)</c> for every operation about that client.
    /// </summary>
    public void Drop<TOperation>(Func<TOperation, bool> matches)
    {
        Interlocked.Increment(ref drops);
        foreach (var request in answers.Keys.OfType<TOperation>().Where(matches))
            answers.Remove(request!);
    }

    /// <summary>Forgets everything: for an administrator's button, when it is not clear what is stale.</summary>
    public void DropAll() => Drop<object>();

    /// <inheritdoc />
    public void Dispose() => answers.Dispose();

    internal TResponse? Find<TResponse>(object request) where TResponse : Result => answers.Get<TResponse>(request);

    // askedAt: Drops when the answer was asked for. Something dropped since, so the answer may be older than the change:
    // it is not kept. Checked after Set, so no drop slips in between.
    internal void Keep(object request, Result answer, TimeSpan lifetime, int askedAt)
    {
        answers.Set(request, answer, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = lifetime, Size = 1 });
        if (Drops != askedAt) answers.Remove(request);
    }
}
