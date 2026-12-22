namespace Lynxford.Operations;

/// <summary>
/// The DI scope one operation runs in, as an HTTP request would: the handler, the data rules and the pipeline steps
/// share its scoped services (one <c>DbContext</c>), and it ends with the call. In Blazor Server the circuit's scope
/// outlives every call, so <see cref="ScopedSender"/> opens one per <c>Send</c>.
/// </summary>
public sealed class OperationScope(IServiceProvider services)
{
    internal IServiceProvider? Caller { get; set; }

    /// <summary>True inside an operation's own scope.</summary>
    public bool IsOperation => Caller is not null;

    /// <summary>
    /// A service of whoever sent the operation, not of the operation: the circuit's signed-in user state
    /// (<c>AuthenticationStateProvider</c>), which a fresh scope would have empty. Outside an operation, this scope's own.
    /// </summary>
    public T FromCaller<T>() where T : notnull =>
        (Caller ?? services).GetService(typeof(T)) is T service
            ? service
            : throw new InvalidOperationException($"No service of type {typeof(T)} is registered.");
}
