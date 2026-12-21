using FluentValidation;

namespace Lynxford.Operations;

/// <summary>
/// Rules that check a request against stored data. <see cref="ValidationBehavior{TMessage, TResponse}"/> runs them only
/// after every request-only validator passed, so a malformed request costs no query, and they report every broken rule
/// at once. Register as scoped: they take a context factory.
/// </summary>
/// <typeparam name="T">The request.</typeparam>
public abstract class DataRules<T> : AbstractValidator<T>
{
    /// <summary>Adds <paramref name="failure"/> as a broken rule; does nothing when it is null (the check passed).</summary>
    protected static void Add(ValidationContext<T> context, Failure? failure)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (failure is null) return;
        if (failure.Errors.Count == 0)
            context.AddFailure("", failure.Message);
        foreach (var error in failure.Errors)
            context.AddFailure(error.Field, error.Message);
    }
}
