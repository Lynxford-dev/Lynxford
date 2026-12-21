namespace Lynxford;

/// <summary>
/// A result type that generic code can fail without knowing it: a pipeline step writes <c>TResult.Fail(failure)</c>.
/// <see cref="Result"/> and <see cref="Result{T}"/> implement it.
/// </summary>
/// <typeparam name="TSelf">The result type itself.</typeparam>
public interface IOperationResult<TSelf> where TSelf : Result, IOperationResult<TSelf>
{
    /// <summary>A failed result of this type.</summary>
    static abstract TSelf Fail(Failure failure);
}
