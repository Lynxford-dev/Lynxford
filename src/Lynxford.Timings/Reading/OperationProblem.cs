namespace Lynxford.Timings;

/// <summary>One call that was slow or threw.</summary>
/// <param name="At">When it ended, UTC.</param>
/// <param name="Operation">The operation's type name.</param>
/// <param name="Outcome"><c>ok</c>, a failure kind, <c>cancelled</c> or <c>exception</c>.</param>
/// <param name="Milliseconds">How long it took.</param>
/// <param name="ErrorType">The exception's type when it threw. Its text goes to the log only: it may be personal data.</param>
/// <param name="UserId">Who sent it, or null when nobody is signed in.</param>
public sealed record OperationProblem(
    DateTime At, string Operation, string Outcome, long Milliseconds, string? ErrorType, string? UserId);
