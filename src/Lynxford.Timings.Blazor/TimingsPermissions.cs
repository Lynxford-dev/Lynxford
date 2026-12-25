namespace Lynxford.Timings.Blazor;

/// <summary>What the app's <c>IPermissionChecker</c> is asked before the page reads anything.</summary>
public static class TimingsPermissions
{
    /// <summary>See the timings: what the app's operations are called, how long they take, and whose call was slow or broke.</summary>
    public const string Read = "lynxford.timings.read";
}
