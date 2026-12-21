using Microsoft.EntityFrameworkCore;

namespace Lynxford.Conventions.Tests.Samples.Shop;

// A service whatever its name: it takes the context factory. ListAsync and Query break the convention.
internal sealed class OrderManager(IDbContextFactory<ShopContext> dbFactory)
{
    public async Task<OrderDto> GetAsync(int id)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Orders.Where(o => o.Id == id).Select(o => new OrderDto(o.Id)).SingleAsync();
    }

    public async Task<List<Order>> ListAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Orders.ToListAsync();
    }

    public static IQueryable<OrderDto> Query(ShopContext db) => db.Orders.Select(o => new OrderDto(o.Id));
}
