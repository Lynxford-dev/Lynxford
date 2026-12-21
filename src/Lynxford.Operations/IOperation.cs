using Mediator;

namespace Lynxford.Operations;

/// <summary>A user action that changes data: checked for permission, validated, then handled.</summary>
/// <typeparam name="TResult"><see cref="Result"/> or a <see cref="Result{T}"/>.</typeparam>
public interface IOperation<TResult> : ICommand<TResult>, IAuthorizedMessage
    where TResult : Result, IOperationResult<TResult>;
