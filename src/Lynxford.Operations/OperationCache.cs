using System.Collections.Concurrent;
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

    // The requests whose answers are on their way. A drop takes out those it is about.
    private readonly ConcurrentDictionary<object, object> loading = new(ReferenceEqualityComparer.Instance);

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
        foreach (var (question, request) in loading)
        {
            if (request is TOperation operation && matches(operation)) loading.TryRemove(question, out _);
        }

        foreach (var request in answers.Keys.OfType<TOperation>().Where(matches))
            answers.Remove(request!);
    }

    /// <summary>Forgets everything: for an administrator's button, when it is not clear what is stale.</summary>
    public void DropAll() => Drop<object>();

    /// <inheritdoc />
    public void Dispose() => answers.Dispose();

    internal TResponse? Find<TResponse>(object request) where TResponse : Result => answers.Get<TResponse>(request);

    // Two equal requests may be on their way at once, so each question is a thing of its own.
    internal object Ask(object request)
    {
        var question = new object();
        loading[question] = request;
        return question;
    }

    internal void EndAsking(object question) => loading.TryRemove(question, out _);

    // Dropped while it was loading: the answer may be older than the change, so it is not kept. Checked after Set, so no drop
    // slips in between.
    internal void Keep(object question, object request, Result answer, TimeSpan lifetime)
    {
        answers.Set(request, answer, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = lifetime, Size = 1 });
        if (!loading.ContainsKey(question)) answers.Remove(request);
    }
}
