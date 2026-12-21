namespace Lynxford.Operations;

/// <summary>
/// Answers whether the current caller has a permission. The app implements it over its own roles; register it scoped,
/// since in Blazor Server the scope is the user's circuit.
/// </summary>
public interface IPermissionChecker
{
    /// <summary>True when the current caller has <paramref name="permission"/>.</summary>
    Task<bool> HasAsync(string permission, CancellationToken ct);
}
