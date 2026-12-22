using System.Runtime.CompilerServices;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Lynxford.Operations.Tests;

public sealed class ScopedSenderTests : IDisposable
{
    private readonly ServiceProvider root;
    private readonly IServiceScope circuitScope;
    private readonly IServiceProvider circuit;

    public ScopedSenderTests()
    {
        var services = new ServiceCollection();
        services.AddMediator((MediatorOptions o) =>
        {
            o.ServiceLifetime = ServiceLifetime.Scoped;
            o.PipelineBehaviors = [typeof(AppStep<,>)];
        });
        services.AddOperationScopes();
        services.AddScoped<UnitOfWork>();
        services.AddScoped<SignedInUser>();
        root = services.BuildServiceProvider();
        circuitScope = root.CreateScope();
        circuit = circuitScope.ServiceProvider;
    }

    public void Dispose()
    {
        circuitScope.Dispose();
        root.Dispose();
    }

    [Fact]
    public async Task Every_send_gets_its_own_scope_and_a_nested_send_shares_it()
    {
        var sender = circuit.GetRequiredService<ISender>();

        var first = await sender.Send(new Probe());
        var second = await sender.Send(new Probe());

        Assert.Same(first.Outer, first.Nested);
        Assert.NotSame(first.Outer, second.Outer);
        Assert.NotSame(circuit.GetRequiredService<UnitOfWork>(), first.Outer);
        Assert.True(first.Outer.Disposed);
    }

    [Fact]
    public async Task The_callers_services_are_reached_from_inside()
    {
        var seen = await circuit.GetRequiredService<ISender>().Send(new Probe());

        Assert.Same(circuit.GetRequiredService<SignedInUser>(), seen.User);
    }

    [Fact]
    public async Task A_stream_keeps_its_own_scope_until_it_ends()
    {
        UnitOfWork? seen = null;

        await foreach (var work in circuit.GetRequiredService<ISender>().CreateStream(new Works()))
        {
            Assert.False(work.Disposed);
            seen = work;
        }

        Assert.NotSame(circuit.GetRequiredService<UnitOfWork>(), seen);
        Assert.True(seen?.Disposed);
    }

    [Fact]
    public async Task A_message_sent_past_the_sender_is_refused_before_its_handler()
    {
        var mediator = circuit.GetRequiredService<IMediator>();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(async () => await mediator.Send(new Probe()));

        Assert.Contains("ISender", error.Message, StringComparison.Ordinal);
        Assert.False(circuit.GetRequiredService<UnitOfWork>().Touched);
    }

    // The app's own first step: it must not run for a refused message.
    internal sealed class AppStep<TMessage, TResponse>(UnitOfWork work) : IPipelineBehavior<TMessage, TResponse>
        where TMessage : IMessage
    {
        public ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
        {
            work.Touched = true;
            return next(message, cancellationToken);
        }
    }

    internal sealed class UnitOfWork : IDisposable
    {
        public bool Touched { get; set; }

        public bool Disposed { get; private set; }

        public void Dispose() => Disposed = true;
    }

    internal sealed class SignedInUser;

    internal sealed record Seen(UnitOfWork Outer, UnitOfWork Nested, SignedInUser User);

    internal sealed record Probe : ICommand<Seen>;

    internal sealed record Inner : IQuery<UnitOfWork>;

    internal sealed record Works : IStreamQuery<UnitOfWork>;

    internal sealed class WorksHandler(UnitOfWork work) : IStreamQueryHandler<Works, UnitOfWork>
    {
        public async IAsyncEnumerable<UnitOfWork> Handle(Works query, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            yield return work;
        }
    }

    internal sealed class ProbeHandler(UnitOfWork work, ISender sender, OperationScope scope) : ICommandHandler<Probe, Seen>
    {
        public async ValueTask<Seen> Handle(Probe command, CancellationToken cancellationToken) =>
            new(work, await sender.Send(new Inner(), cancellationToken), scope.FromCaller<SignedInUser>());
    }

    internal sealed class InnerHandler(UnitOfWork work) : IQueryHandler<Inner, UnitOfWork>
    {
        public ValueTask<UnitOfWork> Handle(Inner query, CancellationToken cancellationToken) => ValueTask.FromResult(work);
    }
}
