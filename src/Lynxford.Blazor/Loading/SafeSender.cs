using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Lynxford.Operations;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Lynxford.Blazor;

/// <summary>
/// Asks the app on behalf of the page. An exception (the database is away, a bug) is logged and becomes a failure with a plain
/// text: otherwise it would end the connection, and with it everything typed on the page.
/// </summary>
internal sealed partial class SafeSender(ISender sender, OperationChecker checker, LynxTexts texts, ILogger<SafeSender> logger)
{
    private static readonly ConcurrentDictionary<Type, bool> Answers = new();

    // The mediator itself, not a sender with a scope for every operation: they would all share the scoped services of the tab.
    private readonly ISender sender = sender is not IMediator ? sender
        : throw new InvalidOperationException("Every operation needs a scope of its own: call AddOperationScopes() after AddMediator.");

    public Task<Result> SendAsync(IMessage operation, CancellationToken cancellationToken = default) =>
        !AnswersWithResult(operation.GetType())
            // Before it runs: found out from the answer, the work would be done and the user told to do it again.
            ? throw new InvalidOperationException($"{operation.GetType().Name} does not answer with a Result, so nobody could say whether it succeeded.")
            : AskAsync(async () => (Result)(await sender.Send((object)operation, cancellationToken))!, failure => failure, operation.GetType().Name, cancellationToken);

    private static bool AnswersWithResult(Type operation) => Answers.GetOrAdd(operation, static type => type.GetInterfaces()
        .Any(i => i.IsGenericType && i.GetGenericArguments() is [var answer] && typeof(Result).IsAssignableFrom(answer)));

    /// <summary>Null when the operation's own validator finds nothing wrong.</summary>
    public Task<Failure?> CheckAsync(IMessage operation) =>
        AskAsync(() => checker.CheckAsync(operation), failure => failure, operation.GetType().Name, CancellationToken.None);

    /// <summary>A question the page asks in its own way.</summary>
    public Task<Result<T>> AskAsync<T>(Func<Task<T>> ask, string what, CancellationToken cancellationToken) =>
        AskAsync<Result<T>>(async () => await ask(), failure => failure, what, cancellationToken);

    [SuppressMessage("Design", "CA1031", Justification = "This is the edge of the app; the exception is logged.")]
    private async Task<T> AskAsync<T>(Func<Task<T>> ask, Func<Failure, T> broken, string what, CancellationToken cancellationToken)
    {
        try
        {
            return await ask();
        }
        catch (Exception e)
        {
            // SQL Server's client often ends a cancelled query with an exception of its own.
            if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(e.Message, e, cancellationToken);
            LogBroken(logger, e, what);
            return broken(Failure.Business(texts.Failed));
        }
    }

    [LoggerMessage(LogLevel.Error, "{Operation} threw; the user was told to try again.")]
    private static partial void LogBroken(ILogger logger, Exception exception, string operation);
}
