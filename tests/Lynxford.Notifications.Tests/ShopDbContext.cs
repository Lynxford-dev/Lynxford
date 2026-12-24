using Lynxford.Data;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications.Tests;

internal sealed class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new OrderConfiguration());
        modelBuilder.ApplyLynxfordNotifications(encrypted: true).ApplyLynxfordConventions();
    }
}
