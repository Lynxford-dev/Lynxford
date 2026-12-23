using Lynxford.Data;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email.Demo.Data;

internal sealed class WorkshopDbContext(DbContextOptions<WorkshopDbContext> options) : DbContext(options)
{
    public DbSet<Repair> Repairs => Set<Repair>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyLynxfordEmail().ApplyLynxfordConventions();
}
