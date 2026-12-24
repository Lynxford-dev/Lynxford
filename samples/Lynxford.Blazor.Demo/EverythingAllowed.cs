using Lynxford.Operations;

namespace Lynxford.Blazor.Demo;

// The demo has no users. An app answers here from the roles of the signed-in one.
internal sealed class EverythingAllowed : IPermissionChecker
{
    public Task<bool> HasAsync(string permission, CancellationToken ct) => Task.FromResult(true);
}
