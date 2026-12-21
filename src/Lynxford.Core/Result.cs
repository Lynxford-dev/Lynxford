using System.Diagnostics.CodeAnalysis;

namespace Lynxford;

/// <summary>
/// The outcome of an action: success, or a <see cref="Lynxford.Failure"/>. <see cref="Result{T}"/> derives from it, so
/// code that only needs to know whether an action failed takes a <see cref="Result"/> and handles both.
/// </summary>
public class Result : IOperationResult<Result>
{
    private static readonly Result Success = new(null);

    private protected Result(Failure? failure) => Failure = failure;

    /// <summary>Why the action failed; null on success.</summary>
    public Failure? Failure { get; }

    /// <summary>True when the action succeeded. When false, <see cref="Failure"/> is set.</summary>
    [MemberNotNullWhen(false, nameof(Failure))]
    public bool IsSuccess => Failure is null;

    /// <summary>A successful outcome.</summary>
    public static Result Ok() => Success;

    /// <summary>A failed outcome.</summary>
    public static Result Fail(Failure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        return new Result(failure);
    }

    /// <summary>A successful outcome carrying <paramref name="value"/>: <c>Result.Ok(client.Id)</c>.</summary>
    public static Result<T> Ok<T>(T value) => new(value, null);

    /// <summary>A failed outcome of an action that would have returned a <typeparamref name="T"/>.</summary>
    public static Result<T> Fail<T>(Failure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        return new Result<T>(default, failure);
    }

    /// <summary>Lets an action write <c>return Failure.NotFound(...)</c>.</summary>
    public static implicit operator Result(Failure failure) => Fail(failure);
}
