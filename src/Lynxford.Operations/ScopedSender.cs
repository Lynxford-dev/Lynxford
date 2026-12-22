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
        if (current.IsOperation)
            return await send(services.GetRequiredService<IMediator>());
        await using var scope = Open();
        return await send(scope.ServiceProvider.GetRequiredService<IMediator>());
    }

    private async IAsyncEnumerable<T> StreamAsync<T>(
        Func<IMediator, IAsyncEnumerable<T>> create, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (current.IsOperation)
        {
            await foreach (var item in create(services.GetRequiredService<IMediator>()).WithCancellation(cancellationToken))
                yield return item;
            yield break;
        }
        await using var scope = Open();
        await foreach (var item in create(scope.ServiceProvider.GetRequiredService<IMediator>()).WithCancellation(cancellationToken))
            yield return item;
    }

    private AsyncServiceScope Open()
    {
        var scope = services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<OperationScope>().Caller = services;
        return scope;
    }
}
