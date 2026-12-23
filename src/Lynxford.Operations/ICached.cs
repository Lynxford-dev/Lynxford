namespace Lynxford.Operations;

/// <summary>
/// Put on a read operation whose answer is slow to get, from an outside service: the answer is remembered for
/// <see cref="CacheFor"/> and given to everyone who sends an equal request. A read without it is never cached. The
/// caller's access is still checked every time. The answer must not depend on who asks, and the operation must
/// be a record of simple values: a list inside compares by reference, so its answer is never found again.
/// </summary>
public interface ICached
{
    /// <summary>The longest an answer may be shown when nobody drops it: <c>TimeSpan.FromHours(1)</c>.</summary>
    static abstract TimeSpan CacheFor { get; }
}
