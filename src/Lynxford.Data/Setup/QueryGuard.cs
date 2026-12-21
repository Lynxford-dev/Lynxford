using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Lynxford.Data;

// Reads every query before EF compiles it and throws on the two that would silently go wrong:
// - one that compares, sorts, groups or computes with an encrypted column: each value has a fresh nonce, so it would
//   match nothing (or measure the ciphertext). Fail closed: an encrypted value may only be read as it is in a Select,
//   or checked for null; any other place is refused.
// - ExecuteDelete on an ISoftDelete entity: it skips the change tracker, so the rows would be removed for good.
internal sealed class QueryGuard : IQueryExpressionInterceptor
{
    // One instance for every context: EF keys its internal service provider by this interceptor, so a new instance
    // per context would build a new provider each time (and EF throws after twenty).
    public static readonly QueryGuard Instance = new();

    private QueryGuard()
    {
    }

    public Expression QueryCompilationStarting(Expression queryExpression, QueryExpressionEventData eventData)
    {
        ArgumentNullException.ThrowIfNull(eventData);
        if (eventData.Context is { } context)
            new Checker(context.Model).Visit(queryExpression);
        return queryExpression;
    }

    private sealed class Checker(IModel model) : ExpressionVisitor
    {
        // Operators whose lambda only shapes the result, so it may read an encrypted value as it is.
        private static readonly HashSet<string> Projections = ["Select", "SelectMany"];

        // Operators that may follow a Select of encrypted values: they pass or count the values, never compare them.
        private static readonly HashSet<string> SafeOnEncryptedValues =
        [
            "Select", "SelectMany", "Where", "Take", "Skip", "TakeWhile", "SkipWhile", "First", "FirstOrDefault",
            "Single", "SingleOrDefault", "Last", "LastOrDefault", "ElementAt", "ElementAtOrDefault", "Count",
            "LongCount", "Any", "All", "DefaultIfEmpty", "Concat", "Cast", "OfType", "AsQueryable",
        ];

        // (type, member) → label: the model's encrypted properties, plus members of projections that carry one, so
        // new { p.Name }.Name is still encrypted. Keyed by the instance's type, so inherited properties are found too.
        private readonly Dictionary<(Type, string), string> members = EncryptedMembers(model);

        // Lambda parameters that stand for an encrypted value: n in Select(p => p.Name).Where(n => …).
        private readonly Dictionary<ParameterExpression, string> parameters = [];

        // Every place plain Visit reaches compares, computes or sorts. The few places that only read go through
        // Project or the null check instead, and never hand an encrypted value to Visit.
        public override Expression? Visit(Expression? node)
        {
            if (node is not null && LabelOf(node) is { } label)
                throw Refused(label);
            return base.Visit(node);
        }

        protected override Expression VisitBinary(BinaryExpression node)
        {
            // p.Phone == null: a null is stored as NULL, so this one comparison is true to the data.
            if (node.NodeType is ExpressionType.Equal or ExpressionType.NotEqual && (IsNull(node.Left) || IsNull(node.Right)))
            {
                ReadOrVisit(node.Left);
                ReadOrVisit(node.Right);
                return node;
            }
            return base.VisitBinary(node);
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Method.Name == "ExecuteDelete" && ElementType(node.Arguments[0].Type) is { } deleted &&
                typeof(ISoftDelete).IsAssignableFrom(deleted))
                throw new InvalidOperationException(
                    $"{deleted.Name} is soft-deleted, and ExecuteDelete would remove its rows for good. Remove the " +
                    "entities through the context, or set DeletedAt with ExecuteUpdate.");

            // ExecuteUpdate(s => s.SetProperty(p => p.Name, value)) arrives as new[] { new(p => p.Name, value) }:
            // the first lambda names the column to write, which reads nothing. The value is checked as usual.
            if (node.Method.Name == "ExecuteUpdate" && node.Arguments is [var updated, NewArrayExpression setters])
            {
                Visit(updated);
                foreach (var setter in setters.Expressions)
                {
                    if (setter is NewExpression { Arguments: [var column, ..] } pair &&
                        Unwrap(column) is LambdaExpression { Body: var written } && LabelOf(written) is not null)
                    {
                        foreach (var value in pair.Arguments.Skip(1))
                            Visit(value);
                    }
                    else
                        Visit(setter);
                }
                return node;
            }

            var type = node.Method.DeclaringType;
            if (type != typeof(Queryable) && type != typeof(Enumerable))
                return base.VisitMethodCall(node);

            // The source first: the operators inside it record what their projections carry.
            var source = node.Arguments[0];
            Visit(source);
            var sourceLabel = ElementLabel(source);
            if (sourceLabel is not null && !SafeOnEncryptedValues.Contains(node.Method.Name))
                throw Refused(sourceLabel);

            foreach (var argument in node.Arguments.Skip(1))
            {
                if (Unwrap(argument) is not LambdaExpression lambda)
                {
                    Visit(argument);
                    continue;
                }
                if (sourceLabel is not null)
                    parameters[lambda.Parameters[0]] = sourceLabel;
                if (Projections.Contains(node.Method.Name))
                    Project(lambda.Body);
                else
                    Visit(lambda.Body);
            }
            return node;
        }

        // A projection's body: the value itself, or an object or array built of values. Anything else is checked.
        private void Project(Expression expression)
        {
            switch (Unwrap(expression))
            {
                case var value when LabelOf(value) is not null:
                    return;
                case NewExpression created:
                    for (var i = 0; i < created.Arguments.Count; i++)
                    {
                        Project(created.Arguments[i]);
                        if (created.Members?[i] is { } member && LabelOf(created.Arguments[i]) is { } label)
                            members[(created.Type, member.Name)] = label;
                    }
                    return;
                case MemberInitExpression initialized:
                    Project(initialized.NewExpression);
                    foreach (var binding in initialized.Bindings)
                    {
                        if (binding is not MemberAssignment assignment)
                        {
                            VisitMemberBinding(binding);
                            continue;
                        }
                        Project(assignment.Expression);
                        if (LabelOf(assignment.Expression) is { } label)
                            members[(initialized.Type, assignment.Member.Name)] = label;
                    }
                    return;
                case NewArrayExpression { NodeType: ExpressionType.NewArrayInit } array:
                    foreach (var item in array.Expressions)
                        Project(item);
                    return;
                default:
                    Visit(expression);
                    return;
            }
        }

        private void ReadOrVisit(Expression expression)
        {
            if (LabelOf(expression) is null)
                Visit(expression);
        }

        private string? LabelOf(Expression expression) => Unwrap(expression) switch
        {
            MemberExpression { Expression: { } instance } member =>
                members.GetValueOrDefault((instance.Type, member.Member.Name)),
            MethodCallExpression { Arguments: [var entity, ConstantExpression { Value: string name }] } call
                when call.Method.DeclaringType == typeof(EF) && call.Method.Name == nameof(EF.Property) =>
                members.GetValueOrDefault((Unwrap(entity).Type, name)),
            ParameterExpression parameter => parameters.GetValueOrDefault(parameter),
            _ => null,
        };

        // What the elements of a sequence carry: people.Select(p => p.Name) yields encrypted names, and so does any
        // operator after it that keeps the same elements (Where, Take, AsNoTracking…).
        private string? ElementLabel(Expression source) => Unwrap(source) switch
        {
            MethodCallExpression { Method.Name: "Select", Arguments: [_, var selector] } =>
                Unwrap(selector) is LambdaExpression lambda ? LabelOf(lambda.Body) : null,
            MethodCallExpression { Arguments: [var inner, ..] } call
                when ElementType(call.Type) is { } element && element == ElementType(inner.Type) => ElementLabel(inner),
            _ => null,
        };

        private static Dictionary<(Type, string), string> EncryptedMembers(IModel model)
        {
            var found = new Dictionary<(Type, string), string>();
            foreach (var entityType in model.GetEntityTypes())
                foreach (var property in entityType.GetProperties())
                    if (property.FindAnnotation(FieldEncryption.Annotation)?.Value is string label)
                        found[(entityType.ClrType, property.Name)] = label;
            return found;
        }

        private static InvalidOperationException Refused(string label) => new(
            $"{label} is encrypted: a query can read it as it is or check it for null, but not filter, sort, group " +
            "or compute with it. Store a FieldKeys.LookupHash of it in a plain column and query that.");

        private static Type? ElementType(Type type) =>
            type == typeof(string) ? null
            : type.GetInterfaces().Append(type)
                .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                ?.GetGenericArguments()[0];

        private static bool IsNull(Expression expression) => Unwrap(expression) is ConstantExpression { Value: null };

        private static Expression Unwrap(Expression expression) =>
            expression is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.Quote } unary
                ? Unwrap(unary.Operand)
                : expression;
    }
}
