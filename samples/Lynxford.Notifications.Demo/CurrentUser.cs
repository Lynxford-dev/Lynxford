using Lynxford.Data;
using Lynxford.Operations;

namespace Lynxford.Notifications.Demo;

internal sealed class CurrentUser(OperationScope scope) : ICurrentUserId<Guid>
{
    public ValueTask<Guid?> GetAsync(CancellationToken ct) => ValueTask.FromResult<Guid?>(scope.FromCaller<WhoAmI>().Person.Id);
}
