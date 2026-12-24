using Microsoft.EntityFrameworkCore;

namespace Lynxford.Data.Tests.Model;

internal sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options)
{
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Article> Articles => Set<Article>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<Parcel> Parcels => Set<Parcel>();
    public DbSet<Person> People => Set<Person>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TestDbContext).Assembly).ApplyLynxfordConventions();
}
