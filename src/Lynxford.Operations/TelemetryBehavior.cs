using System.Diagnostics;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Lynxford.Operations;

/// <summary>
/// Outermost: times every operation, refused and invalid ones too, and records how it ended. An exception is a bug:
/// it marks the activity as an error and is passed on, never turned into a result here. An expected failure is not an
/// error, and neither is a caller who cancelled.
/// </summary>
/// <typeparam name="TMessage">The message.</typeparam>
/// <typeparam name="TResponse">Its result.</typeparam>
public sealed partial class TelemetryBehavior<TMessage, TResponse>(
    ILogger<TelemetryBehavior<TMessage, TResponse>> logger, IEnumerable<IOperationRecorder> recorders)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
    where TResponse : Result, IOperationResult<TResponse>
{
    /// <inheritdoc />
    public async ValueTask<TResponse> Handle(
        TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);
        var operation = typeof(TMessage).Name;
        using var activity = OperationTelemetry.Source.StartActivity(operation);
        var started = Stopwatch.GetTimestamp();
        var outcome = "exception";
        string? errorType = null;
        try
        {
            var response = await next(message, cancellationToken);
            outcome = response.IsSuccess ? "ok" : response.Failure.Kind.ToString();
            return response;
        }
        // Any exception: SQL Server's client often ends a cancelled query with one of its own.
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            outcome = "cancelled"; // the caller left: nothing broke
            throw;
        }
        catch (Exception e)
        {
            // The type only: a message may carry personal data. The exception itself is logged by whoever catches it.
            errorType = e.GetType().FullName;
            activity?.SetTag("error.type", errorType);
            activity?.SetStatus(ActivityStatusCode.Error);
            throw;
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(started);
            activity?.SetTag("operation.outcome", outcome);
            OperationTelemetry.Duration.Record(elapsed.TotalMilliseconds,
                new KeyValuePair<string, object?>("operation", operation), new KeyValuePair<string, object?>("outcome", outcome));
            var isSlow = elapsed > OperationTelemetry.SlowThreshold();
            if (isSlow) LogSlow(operation, (long)elapsed.TotalMilliseconds, outcome);
            foreach (var recorder in recorders)
                await recorder.RecordAsync(new OperationCall(operation, outcome, elapsed, isSlow, errorType));
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Slow operation {Operation}: {ElapsedMs} ms, {Outcome}")]
    private partial void LogSlow(string operation, long elapsedMs, string outcome);
}
