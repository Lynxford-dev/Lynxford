namespace Lynxford.Conventions;

// Thrown by LynxfordConventions; any test framework shows its message, which lists the offenders.
internal sealed class ConventionException(string message) : Exception(message);
