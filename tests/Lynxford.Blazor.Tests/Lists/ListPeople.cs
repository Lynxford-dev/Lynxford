using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Tests;

internal sealed record Person(int Id, string Name, int Age);

internal sealed record ListPeople(string? Search, string? Sort, bool Descending, int Skip, int Take) : IReadOperation<Result<PagedList<Person>>>
{
    public static string Permission => "people.read";

    internal sealed class Handler(PeopleServer server) : IQueryHandler<ListPeople, Result<PagedList<Person>>>
    {
        public ValueTask<Result<PagedList<Person>>> Handle(ListPeople query, CancellationToken cancellationToken)
        {
            server.Asked.Add(query);
            if (server.Failure is { } failure) return ValueTask.FromResult<Result<PagedList<Person>>>(failure);
            var found = server.People.Where(p => p.Name.Contains(query.Search ?? "", StringComparison.Ordinal)).ToList();
            var sorted = query.Descending ? found.OrderByDescending(p => p.Name) : found.OrderBy(p => p.Name);
            return ValueTask.FromResult<Result<PagedList<Person>>>(new PagedList<Person>([.. sorted.Skip(query.Skip).Take(query.Take)], found.Count));
        }
    }
}

internal sealed class PeopleServer
{
    public List<Person> People { get; } = [new(1, "Cid", 30), new(2, "Ann", 41), new(3, "Bob", 9)];
    public List<ListPeople> Asked { get; } = [];
    public Failure? Failure { get; set; }
}
