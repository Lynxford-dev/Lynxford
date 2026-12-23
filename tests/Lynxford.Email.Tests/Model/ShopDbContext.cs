using Lynxford.Data;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email.Tests.Model;

internal sealed class ShopDbContext(DbContextOptions<ShopDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyLynxfordEmail().ApplyLynxfordConventions();
}
