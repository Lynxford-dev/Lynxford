namespace Lynxford.Conventions.Tests.Samples.Suppressions;

// Keeps the convention: the suppression says why.
internal static class WithReason
{
    [Obsolete("Kept for the sample")]
    public static int Old() => 1;

#pragma warning disable CS0618 // The sample calls an obsolete member on purpose.
    public static int Call() => Old();
#pragma warning restore CS0618
}
