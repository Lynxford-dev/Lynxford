using Mediator;

namespace Lynxford.Operations;

/// <summary>
/// Refuses a caller without the message's permission before validation, so they learn nothing about the rules.
/// </summary>
/// <typeparam name="TMessage">The message.</typeparam>
/// <typeparam name="TResponse">Its result.</typeparam>
public sealed class AuthorizationBehavior<TMessage, TResponse>(IPermissionChecker permissions)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage, IAuthorizedMessage
    where TResponse : Result, IOperationResult<TResponse>
{
    /// <inheritdoc />
    public async ValueTask<TResponse> Handle(
        TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);
        return await permissions.HasAsync(TMessage.Permission, cancellationToken)
            ? await next(message, cancellationToken)
            : TResponse.Fail(Failure.Forbidden(Texts.Say(FailureCodes.PermissionDenied), FailureCodes.PermissionDenied));
    }
}
