using System.Runtime.CompilerServices;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Operations;

/// <summary>
/// <see cref="ISender"/> that runs every message in a fresh <see cref="OperationScope"/>. A message sent from inside an
/// operation stays in that operation's scope: one unit of work.
/// </summary>
public sealed class ScopedSender(IServiceProvider services, OperationScope current) : ISender
{
    /// <inheritdoc />
    public ValueTask<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
        RunAsync(m => m.Send(request, cancellationToken));

    /// <inheritdoc />
    public ValueTask<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken = default) =>
        RunAsync(m => m.Send(command, cancellationToken));

    /// <inheritdoc />
    public ValueTask<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken = default) =>
        RunAsync(m => m.Send(query, cancellationToken));

    /// <inheritdoc />
    public ValueTask<object?> Send(object message, CancellationToken cancellationToken = default) =>
        RunAsync(m => m.Send(message, cancellationToken));

    /// <inheritdoc />
    public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamQuery<TResponse> query, CancellationToken cancellationToken = default) =>
        StreamAsync(m => m.CreateStream(query, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) =>
        StreamAsync(m => m.CreateStream(request, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamCommand<TResponse> command, CancellationToken cancellationToken = default) =>
        StreamAsync(m => m.CreateStream(command, cancellationToken), cancellationToken);

    /// <inheritdoc />
    public IAsyncEnumerable<object?> CreateStream(object message, CancellationToken cancellationToken = default) =>
        StreamAsync(m => m.CreateStream(message, cancellationToken), cancellationToken);

    private async ValueTask<T> RunAsync<T>(Func<IMediator, ValueTask<T>> send)
    {
        await using var opened = OpenUnlessInside();
        return await send(MediatorOf(opened));
    }

    private async IAsyncEnumerable<T> StreamAsync<T>(
        Func<IMediator, IAsyncEnumerable<T>> create, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var opened = OpenUnlessInside();
        await foreach (var item in create(MediatorOf(opened)).WithCancellation(cancellationToken))
            yield return item;
    }

    private IMediator MediatorOf(AsyncServiceScope? opened) =>
        (opened?.ServiceProvider ?? services).GetRequiredService<IMediator>();

    // Null inside an operation: the message joins its scope, and whoever opened that scope disposes it.
    private AsyncServiceScope? OpenUnlessInside()
    {
        if (current.IsOperation) return null;
        var scope = services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<OperationScope>().Caller = services;
        return scope;
    }
}
