using System.Diagnostics.CodeAnalysis;

namespace Lynxford;

/// <summary>The outcome of an action that returns a value: the value, or a <see cref="Lynxford.Failure"/>.</summary>
/// <typeparam name="T">The value's type.</typeparam>
public sealed class Result<T> : Result, IOperationResult<Result<T>>
{
    internal Result(T? value, Failure? failure) : base(failure) => Value = value;

    /// <summary>The value; set when <see cref="IsSuccess"/> is true.</summary>
    public T? Value { get; }

    // Failure and IsSuccess are restated, not changed: MemberNotNullWhen may name only this class's own members,
    // and without them the compiler would not know Value is set after a success check.

    /// <summary>Why the action failed; null on success.</summary>
    public new Failure? Failure => base.Failure;

    /// <summary>True when the action succeeded: <see cref="Value"/> is set. When false, <see cref="Failure"/> is set.</summary>
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Failure))]
    public new bool IsSuccess => base.IsSuccess;

    /// <summary>
    /// Lets an action write <c>return value</c>. C# allows no such conversion from an interface type: use
    /// <see cref="Result.Ok{T}(T)"/> there.
    /// </summary>
    public static implicit operator Result<T>(T value) => new(value, null);

    /// <summary>Lets an action write <c>return Failure.NotFound(...)</c>.</summary>
    public static implicit operator Result<T>(Failure failure) => Result.Fail<T>(failure);

    // Explicit: a static member on a generic type is callable only as Result<T>.Fail, which CA1000 forbids; through
    // the interface it is reached only by generic code.
    static Result<T> IOperationResult<Result<T>>.Fail(Failure failure) => Result.Fail<T>(failure);
}
