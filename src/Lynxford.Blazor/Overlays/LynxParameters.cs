using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;

namespace Lynxford.Blazor;

/// <summary>
/// The parameters of a dialog, checked by the compiler: <c>new() { { d => d.OrderId, id }, { d => d.CanEdit, true } }</c>.
/// </summary>
/// <typeparam name="TDialog">The dialog's component.</typeparam>
[SuppressMessage("Naming", "CA1710", Justification = "It is a collection only for the initializer's sake.")]
public sealed class LynxParameters<TDialog> : IEnumerable<KeyValuePair<string, object?>> where TDialog : IComponent
{
    internal Dictionary<string, object?> Values { get; } = [];

    /// <summary>Sets one parameter.</summary>
    public void Add<TValue>(Expression<Func<TDialog, TValue>> parameter, TValue value)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        if (parameter.Body is not MemberExpression { Member: var member, Expression: ParameterExpression })
            throw new ArgumentException($"Name a parameter of {typeof(TDialog).Name}: d => d.OrderId.", nameof(parameter));
        Values.Add(member.Name, value);
    }

    /// <inheritdoc />
    public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() => Values.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
