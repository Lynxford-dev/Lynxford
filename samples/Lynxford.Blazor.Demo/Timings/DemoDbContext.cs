using Lynxford.Data;
using Lynxford.Timings;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Blazor.Demo.Timings;

// Only for the timings; the shop itself lives in memory.
internal sealed class DemoDbContext(DbContextOptions<DemoDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyLynxfordTimings().ApplyLynxfordConventions();
}
