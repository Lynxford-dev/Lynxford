namespace Lynxford;

/// <summary>An expected failure: something the caller can show or act on.</summary>
/// <param name="Kind">What went wrong. The UI decides what to do by this, never by the message.</param>
/// <param name="Code">
/// A stable code for a caller that must tell two failures of one kind apart, such as
/// <see cref="FailureCodes.Concurrency"/>. A factory given no code uses the kind's name.
/// </param>
/// <param name="Message">Text for the user.</param>
/// <param name="Errors">The broken fields of a <see cref="FailureKind.Validation"/> failure; empty for other kinds.</param>
public sealed record Failure(FailureKind Kind, string Code, string Message, IReadOnlyList<FieldError> Errors)
{
    /// <summary>The input is wrong, optionally in one named field.</summary>
    public static Failure Validation(string message, string? field = null) =>
        new(FailureKind.Validation, nameof(FailureKind.Validation), message, field is null ? [] : [new FieldError(field, message)]);

    /// <summary>The input is wrong in several fields at once. The message lists them all.</summary>
    public static Failure Validation(IReadOnlyList<FieldError> errors)
    {
        ArgumentOutOfRangeException.ThrowIfZero(errors.Count);
        var message = string.Join(" ", errors.Select(e => e.Message).Distinct());
        return new(FailureKind.Validation, nameof(FailureKind.Validation), message, errors);
    }

    /// <summary>A business rule forbids the action.</summary>
    public static Failure Business(string message, string? code = null) => Of(FailureKind.Business, message, code);

    /// <summary>The thing asked for does not exist.</summary>
    public static Failure NotFound(string message, string? code = null) => Of(FailureKind.NotFound, message, code);

    /// <summary>The caller is not allowed to do this.</summary>
    public static Failure Forbidden(string message, string? code = null) => Of(FailureKind.Forbidden, message, code);

    /// <summary>Someone else changed the data first.</summary>
    public static Failure Conflict(string message, string? code = null) => Of(FailureKind.Conflict, message, code);

    /// <summary>Equal when kind, code, message and every field error are equal, so a test can compare whole failures.</summary>
    public bool Equals(Failure? other) =>
        other is not null && Kind == other.Kind && Code == other.Code && Message == other.Message
        && Errors.SequenceEqual(other.Errors);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(Kind, Code, Message, Errors.Count);

    private static Failure Of(FailureKind kind, string message, string? code) => new(kind, code ?? kind.ToString(), message, []);
}
