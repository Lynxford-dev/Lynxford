using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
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
    // With the class around it: "Create.Command" and "Delete.Command" are two operations.
    private static readonly string Operation =
        typeof(TMessage).DeclaringType is { } around ? $"{around.Name}.{typeof(TMessage).Name}" : typeof(TMessage).Name;

    /// <inheritdoc />
    public async ValueTask<TResponse> Handle(
        TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);
        var operation = Operation;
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
                await RecordAsync(recorder, new OperationCall(operation, outcome, elapsed, isSlow, errorType));
        }
    }

    [SuppressMessage("Design", "CA1031", Justification =
        "The operation is already done: an exception here would tell the user that it was not, and it would be done twice.")]
    private async Task RecordAsync(IOperationRecorder recorder, OperationCall finished)
    {
        try
        {
            await recorder.RecordAsync(finished);
        }
        catch (Exception e)
        {
            LogNotRecorded(e, finished.Operation);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The finished operation {Operation} was not recorded")]
    private partial void LogNotRecorded(Exception exception, string operation);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Slow operation {Operation}: {ElapsedMs} ms, {Outcome}")]
    private partial void LogSlow(string operation, long elapsedMs, string outcome);
}
