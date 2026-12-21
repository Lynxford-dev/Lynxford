using FluentValidation.Results;

namespace Lynxford;

/// <summary>Turns a FluentValidation result into a Lynxford <see cref="Failure"/>.</summary>
public static class ValidationResultExtensions
{
    /// <summary>
    /// Null when the request is valid; otherwise one <see cref="FailureKind.Validation"/> failure carrying every broken
    /// field. Reads as one line in an action: <c>if (validator.Validate(request).ToFailure() is { } invalid) return invalid;</c>
    /// </summary>
    public static Failure? ToFailure(this ValidationResult result) =>
        result.IsValid
            ? null
            : Failure.Validation(result.Errors.Select(e => new FieldError(e.PropertyName, e.ErrorMessage)).ToList());
}
