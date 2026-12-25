using Lynxford.Data;

namespace Lynxford.Blazor.Demo.Timings;

// The demo has no users. An app answers with the id of the signed-in one.
internal sealed class Nobody : ICurrentUserId<Guid>
{
    public ValueTask<Guid?> GetAsync(CancellationToken ct) => ValueTask.FromResult<Guid?>(null);
}
