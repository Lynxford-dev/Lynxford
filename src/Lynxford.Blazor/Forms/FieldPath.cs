using System.Linq.Expressions;

namespace Lynxford.Blazor;

/// <summary>Which field an error belongs to: <c>form.Title</c> on the page is <c>Input.Title</c> in the operation.</summary>
internal static class FieldPath
{
    /// <summary>The members a bound value is read through: <c>() => form.Owner.Name</c> gives <c>form.Owner.Name</c>.</summary>
    public static string? Of(LambdaExpression? value)
    {
        var members = new Stack<string>();
        for (var node = value?.Body; node is MemberExpression member; node = member.Expression)
            members.Push(member.Member.Name);
        return members.Count == 0 ? null : string.Join('.', members);
    }

    /// <summary>How many names, counted from the end, two paths share: the more, the surer they are one field.</summary>
    public static int Match(string field, string error)
    {
        var ends = field.Split('.').Reverse().Zip(error.Split('.').Reverse());
        return ends.TakeWhile(p => string.Equals(p.First, p.Second, StringComparison.OrdinalIgnoreCase)).Count();
    }

    /// <summary>True when <paramref name="error"/> is the path the page named itself, or ends with it.</summary>
    public static bool IsNamed(string named, string error) => Match(named, error) == named.Split('.').Length;
}
