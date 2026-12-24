using Lynxford.Data;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications.Demo;

internal sealed class OfficeDbContext(DbContextOptions<OfficeDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyLynxfordNotifications().ApplyLynxfordConventions();
}
