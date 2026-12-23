using System.Linq.Expressions;
using Mediator;

namespace Lynxford.Blazor;

/// <summary>The name a property of the operation has in a <see cref="FieldError"/>.</summary>
internal static class FieldPath
{
    /// <summary>
    /// <c>() => command.Owner.Name</c> and <c>(SaveNote o) => o.Owner.Name</c> give <c>Owner.Name</c>, a list item
    /// <c>Contacts[1].Email</c>; null when the lambda does not read a property of an operation.
    /// </summary>
    public static string? Of(LambdaExpression? property)
    {
        var path = "";
        var node = property?.Body;
        while (node is not null && !node.Type.IsAssignableTo(typeof(IMessage)))
            switch (node)
            {
                case MemberExpression member:
                    path = $".{member.Member.Name}{path}";
                    node = member.Expression;
                    break;
                case MethodCallExpression { Method.Name: "get_Item", Object: { } list, Arguments: [var index] }:
                    path = $"[{Expression.Lambda(index).Compile(preferInterpretation: true).DynamicInvoke()}]{path}";
                    node = list;
                    break;
                default:
                    return null;
            }
        return node is null || path.Length == 0 ? null : path[1..];
    }
}
