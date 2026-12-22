namespace Lynxford.Operations;

/// <summary>
/// Answers whether the current caller has a permission. The app implements it over its own roles; register it scoped.
/// With <see cref="OperationScopeExtensions.AddOperationScopes"/> it is created in the operation's scope, not the
/// circuit's, so it takes the signed-in user from <see cref="OperationScope.FromCaller{T}"/>, never from its constructor.
/// </summary>
public interface IPermissionChecker
{
    /// <summary>True when the current caller has <paramref name="permission"/>.</summary>
    Task<bool> HasAsync(string permission, CancellationToken ct);
}
