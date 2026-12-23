using System.Linq.Expressions;
using Lynxford.Operations;

namespace Lynxford.Blazor.Tests;

public sealed class FieldPathTests
{
    private readonly Order command = new();
    private readonly Person form = new();

    [Fact]
    public void A_property_is_named_by_its_path_inside_the_operation()
    {
        Assert.Equal("Number", FieldPath.Of(() => command.Number));
        Assert.Equal("Owner.Name", FieldPath.Of(() => command.Owner.Name));
        Assert.Equal("Owner.Name", FieldPath.Of((Order o) => o.Owner.Name));
    }

    [Fact]
    public void A_list_item_is_named_with_its_index()
    {
        var index = 1;

        Assert.Equal("Contacts[1].Name", FieldPath.Of(() => command.Contacts[index].Name));
    }

    [Fact]
    public void What_is_not_read_from_an_operation_has_no_name()
    {
        Expression<Func<Order>> whole = () => command;

        Assert.Null(FieldPath.Of(() => form.Name));
        Assert.Null(FieldPath.Of((Person p) => p.Name));
        Assert.Null(FieldPath.Of(whole));
        Assert.Null(FieldPath.Of(null));
    }

    internal sealed class Person
    {
        public string? Name { get; set; }
    }

#pragma warning disable MSG0005 // Never sent, only read by the lambdas above: it needs no handler.
    internal sealed record Order : IReadOperation<Result>
    {
        public static string Permission => "orders";
        public string? Number { get; set; }
        public Person Owner { get; } = new();
        public List<Person> Contacts { get; } = [new(), new()];
    }
#pragma warning restore MSG0005
}
