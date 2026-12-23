using System.Diagnostics.CodeAnalysis;
using Lynxford.Data;
using Lynxford.Operations;
using Microsoft.Extensions.Logging;

namespace Lynxford.Timings;

// Scoped, because the user is; what it collects goes into the one buffer of the app.
internal sealed partial class TimingsRecorder<TUserId>(
    TimingsBuffer buffer, ICurrentUserId<TUserId> currentUser, ILogger<TimingsRecorder<TUserId>> logger)
    : IOperationRecorder where TUserId : struct
{
    public async ValueTask RecordAsync(OperationCall finished) =>
        buffer.Add(finished, TimingsBuffer.IsProblem(finished) ? await FindUserAsync() : null);

    // The user may be gone by now, the tab closed: the call is still worth keeping, and nothing here may break it.
    [SuppressMessage("Design", "CA1031", Justification =
        "The operation is already done: whatever the user lookup throws, its answer must reach the caller.")]
    private async Task<string?> FindUserAsync()
    {
        try
        {
            return (await currentUser.GetAsync(CancellationToken.None))?.ToString();
        }
        catch (Exception e)
        {
            LogNoUser(e);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "A slow or broken operation is kept without its user")]
    private partial void LogNoUser(Exception exception);
}
