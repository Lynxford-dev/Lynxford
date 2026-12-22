using System.Diagnostics.CodeAnalysis;

namespace Lynxford;

/// <summary>The value an action answers with once its last step succeeded.</summary>
public static class ResultExtensions
{
    /// <summary>
    /// Success gives <paramref name="value"/>, a failure passes through: <c>return await db.SaveAsync(ct).Then(() =&gt; client.Id);</c>.
    /// The value is read only after a success, so it may be what the step itself set — a new row version. It only builds the
    /// answer: an exception from it is a bug and is thrown, with the step already done. A step that can fail is written as
    /// its own step with an early return.
    /// </summary>
    [SuppressMessage("Style", "VSTHRD200", Justification = "A link of a chain: SaveAsync(ct).Then(…) reads as one sentence.")]
    [SuppressMessage("Usage", "VSTHRD003", Justification = "The step is started in the same expression and awaited at once.")]
    public static async Task<Result<T>> Then<T>(this Task<Result> step, Func<T> value)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(value);
        var done = await step;
        return done.IsSuccess ? Result.Ok(value()) : done.Failure;
    }
}
