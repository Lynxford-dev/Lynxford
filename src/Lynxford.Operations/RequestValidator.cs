using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Operations;

/// <summary>
/// Checks an operation with its own validators and does not run it: what a form asks while the user is still typing.
/// <see cref="DataRules{T}"/> are left out, they read the database; the pipeline runs them on the real send.
/// </summary>
public sealed class RequestValidator(IServiceProvider services)
{
    /// <summary>Null when the request is valid; otherwise one failure carrying every broken field.</summary>
    public async Task<Failure?> ValidateAsync(IMessage operation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        // A scope like the one the send will have: a validator may take scoped services.
        await using var scope = services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
        if (scope.ServiceProvider.GetService<OperationScope>() is { } operationScope)
            operationScope.Caller = services;

        var type = operation.GetType();
        var dataRules = typeof(DataRules<>).MakeGenericType(type);
        var context = new ValidationContext<object>(operation);
        foreach (var validator in scope.ServiceProvider.GetServices(typeof(IValidator<>).MakeGenericType(type)).Cast<IValidator>())
            if (!dataRules.IsInstanceOfType(validator)
                && (await validator.ValidateAsync(context, cancellationToken)).ToFailure() is { } invalid)
                return invalid;
        return null;
    }
}
