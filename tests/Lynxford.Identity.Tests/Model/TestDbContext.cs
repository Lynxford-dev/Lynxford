using Lynxford.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Identity.Tests.Model;

internal class TestDbContext(DbContextOptions options)
    : IdentityDbContext<TestUser, IdentityRole<Guid>, Guid>(options)
{
    public const string Support = "Support";

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyLynxfordIdentity(Support);
        builder.ApplyLynxfordConventions();
    }
}
