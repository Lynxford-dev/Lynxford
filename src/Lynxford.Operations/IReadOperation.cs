using Mediator;

namespace Lynxford.Operations;

/// <summary>A user action that only reads: checked for permission, then handled. Nothing to validate or save.</summary>
/// <typeparam name="TResult">A <see cref="Result{T}"/> carrying the DTOs.</typeparam>
public interface IReadOperation<TResult> : IQuery<TResult>, IAuthorizedMessage
    where TResult : Result, IOperationResult<TResult>;
