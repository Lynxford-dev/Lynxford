using Microsoft.EntityFrameworkCore;

namespace Lynxford.Conventions.Tests.Samples.Shop;

// Keeps the convention: every entity is configured in its own file.
internal sealed class ShopContext(DbContextOptions<ShopContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ShopContext).Assembly);
}
