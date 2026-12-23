using System.Diagnostics.CodeAnalysis;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Lynxford.Blazor;

/// <summary>
/// Sends an operation from the page. An exception (the database is away, a bug) is logged and becomes a failure with a plain
/// text: otherwise it would end the connection, and with it everything typed on the page.
/// </summary>
internal sealed partial class SafeSender(ISender sender, LynxTexts texts, ILogger<SafeSender> logger)
{
    [SuppressMessage("Design", "CA1031", Justification = "This is the edge of the app; the exception is logged.")]
    public async Task<Result> SendAsync(IMessage operation, CancellationToken cancellationToken = default)
    {
        try
        {
            return (Result)(await sender.Send((object)operation, cancellationToken))!;
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            LogBroken(logger, e, operation.GetType());
            return Failure.Business(texts.Failed);
        }
    }

    [LoggerMessage(LogLevel.Error, "{Operation} threw; the user was told to try again.")]
    private static partial void LogBroken(ILogger logger, Exception exception, Type operation);
}
