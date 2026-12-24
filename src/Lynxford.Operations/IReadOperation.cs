using Mediator;

namespace Lynxford.Operations;

/// <summary>A user action that only reads: checked for permission, then handled. Nothing to save; a validator of its
/// own, for a page or a period a caller could get wrong, runs too.</summary>
/// <typeparam name="TResult">A <see cref="Result{T}"/> carrying the DTOs.</typeparam>
public interface IReadOperation<TResult> : IQuery<TResult>, IAuthorizedMessage
    where TResult : Result, IOperationResult<TResult>;
