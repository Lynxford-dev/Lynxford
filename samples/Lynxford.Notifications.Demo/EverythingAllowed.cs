using Lynxford.Operations;

namespace Lynxford.Notifications.Demo;

// An app answers here from the roles of the signed-in user.
internal sealed class EverythingAllowed : IPermissionChecker
{
    public Task<bool> HasAsync(string permission, CancellationToken ct) => Task.FromResult(true);
}
