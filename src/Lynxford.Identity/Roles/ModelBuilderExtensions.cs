using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Lynxford.Identity;

/// <summary>Model setup for Identity on Lynxford.</summary>
public static class ModelBuilderExtensions
{
    /// <summary>
    /// Seeds <see cref="LynxfordRoles"/> and <paramref name="appRoles"/> into the role table, so migrations create them.
    /// A role's id comes from its name: the same in every build, nothing to write by hand. Call it after
    /// <c>base.OnModelCreating</c> of an <c>IdentityDbContext</c> with <see cref="Guid"/> roles.
    /// </summary>
    public static ModelBuilder ApplyLynxfordIdentity(this ModelBuilder modelBuilder, params IEnumerable<string> appRoles)
    {
        var role = modelBuilder.Model.GetEntityTypes()
            .SingleOrDefault(t => t.BaseType is null && typeof(IdentityRole<Guid>).IsAssignableFrom(t.ClrType))
            ?? throw new InvalidOperationException(
                "No role entity in the model: call ApplyLynxfordIdentity after base.OnModelCreating of an " +
                "IdentityDbContext whose roles derive from IdentityRole<Guid>.");

        modelBuilder.Entity(role.ClrType).HasData(LynxfordRoles.All.Concat(appRoles).Select(Seed));
        return modelBuilder;
    }

    // Every seeded value must be the same in every build, or each build looks like a model change and Migrate fails.
    // NormalizedName is what Identity looks roles up by: upper case, like its default normalizer.
    private static object Seed(string name)
    {
        var id = new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(name)).AsSpan(0, 16));
        return new { Id = id, Name = name, NormalizedName = name.ToUpperInvariant(), ConcurrencyStamp = id.ToString() };
    }
}
