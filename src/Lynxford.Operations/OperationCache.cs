using System.Diagnostics;
using Microsoft.Extensions.Caching.Memory;

namespace Lynxford.Operations;

/// <summary>
/// Remembers the answers of slow reads in this server's memory. A handler asks it, so the caller's permission and access
/// were already checked: <c>cache.GetOrLoadAsync(request, group, lifetime, ct => AskAsync(request, ct), ct)</c>.
/// Everyone who sends an equal request gets the same answer, so cache only what does not depend on who asks. Register as
/// a singleton.
/// </summary>
public sealed class OperationCache : IDisposable
{
    // Counts answers, not bytes: enough while answers are small. Big ones would need their size in bytes here.
    private readonly MemoryCache answers = new(new MemoryCacheOptions { SizeLimit = 10_000 });

    private int drops;

    /// <summary>
    /// The remembered answer to an equal request, or the one <paramref name="load"/> gives now. Only a success is
    /// remembered: after a failure the next call asks again.
    /// </summary>
    /// <param name="request">
    /// The key, every argument included: the operation is a record of simple values. A list inside compares by reference,
    /// so such a request never finds its answer.
    /// </param>
    /// <param name="group">
    /// What <see cref="Drop"/> forgets together: the record the answer is about, such as <c>$"tax:{ClientId}"</c>.
    /// </param>
    /// <param name="lifetime">The longest an answer may be shown, in case nobody drops it.</param>
    /// <param name="load">The slow call. Its answer is shared between callers, so nobody may change it.</param>
    /// <param name="ct">Cancels the slow call.</param>
    public async ValueTask<TResult> GetOrLoadAsync<TResult>(
        IReadOperation<TResult> request, string group, TimeSpan lifetime,
        Func<CancellationToken, Task<TResult>> load, CancellationToken ct)
        where TResult : Result, IOperationResult<TResult>
    {
        ArgumentNullException.ThrowIfNull(load);
        var key = new Key(group, request);
        var found = answers.TryGetValue(key, out TResult? remembered);
        Activity.Current?.SetTag("operation.cached", found);
        if (found) return remembered!;

        var before = Volatile.Read(ref drops);
        var answer = await load(ct);
        if (!answer.IsSuccess) return answer;

        answers.Set(key, answer, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = lifetime, Size = 1 });
        // Dropped while loading: the answer may be older than the drop. Checked after Set, so no drop slips in between.
        if (Volatile.Read(ref drops) != before) answers.Remove(key);
        return answer;
    }

    /// <summary>Forgets every answer of <paramref name="group"/>. Call it after the change is saved, never before, or when a user asks for fresh data.</summary>
    public void Drop(string group)
    {
        Interlocked.Increment(ref drops);
        foreach (var key in answers.Keys.OfType<Key>().Where(k => k.Group == group))
            answers.Remove(key);
    }

    /// <summary>Forgets everything: for an administrator's button, when it is not clear what is stale.</summary>
    public void DropAll()
    {
        Interlocked.Increment(ref drops);
        answers.Clear();
    }

    /// <inheritdoc />
    public void Dispose() => answers.Dispose();

    private sealed record Key(string Group, object Request);
}
