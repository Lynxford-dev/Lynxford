using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace Lynxford.Blazor;

/// <summary>
/// Runs the page's own code after a click, a drop, a save. An exception is logged and the user is told; nothing on the page is lost,
/// while an error boundary would throw away what it holds, and without one the connection would end.
/// </summary>
internal sealed partial class PageGuard(LynxToasts toasts, LynxTexts texts, ILogger<PageGuard> logger)
{
    /// <summary>False when it threw.</summary>
    [SuppressMessage("Design", "CA1031", Justification = "This is the edge of the app; the exception is logged.")]
    public async Task<bool> RunAsync(Func<Task> act, string where, string? told = null)
    {
        try
        {
            await act();
            return true;
        }
        catch (OperationCanceledException)
        {
            // As Blazor itself does: whoever cancelled it knows.
            return true;
        }
        catch (Exception e)
        {
            LogBroken(logger, e, where);
            toasts.Error(told ?? texts.Failed);
            return false;
        }
    }

    [LoggerMessage(LogLevel.Error, "The page's {Handler} threw; the user was told, the page lives on.")]
    private static partial void LogBroken(ILogger logger, Exception exception, string handler);
}
