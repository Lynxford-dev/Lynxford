using System.Diagnostics;
using Mediator;

namespace Lynxford.Operations;

/// <summary>
/// Answers an <see cref="ICached"/> read from <see cref="OperationCache"/>. The last step before the handler, so whoever
/// gets a remembered answer has passed every check. <see cref="OperationCacheExtensions.AddOperationCache"/> puts it there.
/// </summary>
/// <typeparam name="TMessage">The read operation.</typeparam>
/// <typeparam name="TResponse">Its result.</typeparam>
public sealed class CacheBehavior<TMessage, TResponse>(OperationCache cache) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IReadOperation<TResponse>, ICached
    where TResponse : Result, IOperationResult<TResponse>
{
    /// <inheritdoc />
    public async ValueTask<TResponse> Handle(
        TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);
        var remembered = cache.Find<TResponse>(message);
        Activity.Current?.SetTag("operation.cached", remembered is not null);
        if (remembered is not null) return remembered;

        var question = cache.Ask(message);
        try
        {
            var answer = await next(message, cancellationToken);
            // Only a success: after a failure the next call asks again.
            if (answer.IsSuccess) cache.Keep(question, message, answer, TMessage.CacheFor);
            return answer;
        }
        finally
        {
            cache.EndAsking(question);
        }
    }
}
