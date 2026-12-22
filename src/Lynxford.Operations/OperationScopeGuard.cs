using Mediator;

namespace Lynxford.Operations;

/// <summary>
/// Refuses a message sent past <see cref="ScopedSender"/> (through <see cref="IMediator"/>): it would run in the
/// caller's scope, a circuit's that lives for hours, with scoped services shared by every click of the tab.
/// Streams are not checked: <c>CreateStream</c> does not go through these behaviours, and an operation is never a stream.
/// Registered first by <see cref="OperationScopeExtensions.AddOperationScopes"/>.
/// </summary>
public sealed class OperationScopeGuard<TMessage, TResponse>(OperationScope scope) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    /// <inheritdoc />
    public ValueTask<TResponse> Handle(
        TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);
        return scope.IsOperation
            ? next(message, cancellationToken)
            : throw new InvalidOperationException(
                $"{typeof(TMessage).Name} was sent outside its own operation scope: send messages through ISender, never IMediator.");
    }
}
