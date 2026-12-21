namespace Lynxford.Conventions.Tests.Samples.Suppressions;

// Breaks the convention: the suppression on the next lines gives no reason.
internal static class NoReason
{
#pragma warning disable CS0618
    public static int Call() => WithReason.Old();
#pragma warning restore CS0618
}
