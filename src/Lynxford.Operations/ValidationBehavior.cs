using FluentValidation;
using Mediator;

namespace Lynxford.Operations;

/// <summary>
/// Runs the request's own validators, then its <see cref="DataRules{T}"/>; the first that fails answers with every
/// broken field it found, and the handler never runs.
/// </summary>
/// <typeparam name="TMessage">The message.</typeparam>
/// <typeparam name="TResponse">Its result.</typeparam>
public sealed class ValidationBehavior<TMessage, TResponse>(IEnumerable<IValidator<TMessage>> validators)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage, IAuthorizedMessage
    where TResponse : Result, IOperationResult<TResponse>
{
    /// <inheritdoc />
    public async ValueTask<TResponse> Handle(
        TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);
        // The order is the behaviour's, not the registration's: data rules last.
        foreach (var validator in validators.OrderBy(v => v is DataRules<TMessage>))
            if ((await validator.ValidateAsync(message, cancellationToken)).ToFailure() is { } invalid)
                return TResponse.Fail(invalid);
        return await next(message, cancellationToken);
    }
}
