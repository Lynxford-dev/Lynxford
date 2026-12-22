namespace Lynxford;

/// <summary>The codes of failures Lynxford itself returns, for a caller that shows its own text for them.</summary>
public static class FailureCodes
{
    /// <summary>Someone else saved the same row after it was loaded.</summary>
    public const string Concurrency = "Lynxford.Concurrency";

    /// <summary>The save would break a unique index: the value is already taken.</summary>
    public const string Duplicate = "Lynxford.Duplicate";

    /// <summary>The caller does not have the permission the operation names.</summary>
    public const string PermissionDenied = "Lynxford.PermissionDenied";
}
