using FluentValidation;

namespace Lynxford.Operations;

/// <summary>
/// Rules that check a request against stored data. <see cref="ValidationBehavior{TMessage, TResponse}"/> runs them only
/// after every request-only validator passed, so a malformed request costs no query, and they report every broken rule
/// at once. Register as scoped: they take the operation's context.
/// </summary>
/// <typeparam name="T">The request.</typeparam>
public abstract class DataRules<T> : AbstractValidator<T>
{
    /// <summary>
    /// A rule about the request and the stored data, written as a method that returns what is wrong, or null:
    /// <c>Check((r, ct) => checks.CodeIsFreeAsync(r.Code, ct));</c>. Every check runs, one after another; all their failures are
    /// reported together as one <see cref="FailureKind.Validation"/>, so only a failure's message and fields are kept, not
    /// its kind or code. A failure the UI must tell apart is returned by the handler.
    /// </summary>
    protected void Check(Func<T, CancellationToken, Task<Failure?>> check)
    {
        ArgumentNullException.ThrowIfNull(check);
        RuleFor(x => x).CustomAsync(async (request, context, ct) => Add(context, await check(request, ct)));
    }

    /// <summary>The same for a rule on data the operation has already loaded.</summary>
    protected void Check(Func<T, Failure?> check)
    {
        ArgumentNullException.ThrowIfNull(check);
        RuleFor(x => x).Custom((request, context) => Add(context, check(request)));
    }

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
