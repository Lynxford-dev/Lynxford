namespace Lynxford.Operations;

/// <summary>One finished operation. Its arguments are not here: they may be personal data.</summary>
/// <param name="Operation">The operation's type name.</param>
/// <param name="Outcome"><c>ok</c>, a <see cref="FailureKind"/>, <c>cancelled</c> or <c>exception</c>.</param>
/// <param name="Elapsed">How long it took.</param>
/// <param name="IsSlow">Slow enough to be logged as a warning.</param>
/// <param name="ErrorType">The exception's type when it threw, otherwise null.</param>
public sealed record OperationCall(string Operation, string Outcome, TimeSpan Elapsed, bool IsSlow, string? ErrorType);
