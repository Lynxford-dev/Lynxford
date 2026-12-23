using Lynxford.Operations;
using Mediator;

namespace Lynxford.Blazor.Demo.Shop;

public sealed record FindCustomers(string Text) : IReadOperation<Result<IReadOnlyList<LynxOption<string?>>>>
{
    public static string Permission => "orders.read";

    internal sealed class Handler(RepairShop shop) : IQueryHandler<FindCustomers, Result<IReadOnlyList<LynxOption<string?>>>>
    {
        public async ValueTask<Result<IReadOnlyList<LynxOption<string?>>>> Handle(FindCustomers query, CancellationToken cancellationToken)
        {
            await shop.WaitAsync(cancellationToken);
            return Result.Ok<IReadOnlyList<LynxOption<string?>>>([.. shop.All()
                .Where(o => o.Customer.Contains(query.Text, StringComparison.CurrentCultureIgnoreCase))
                .CountBy(o => o.Customer)
                .OrderBy(c => c.Key)
                .Take(20)
                .Select(c => new LynxOption<string?>(c.Key, c.Key, $"{c.Value} orders"))]);
        }
    }
}
