using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Data.Tests.Model;

internal sealed class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    // The same index name as Label's, without a message of its own.
    public void Configure(EntityTypeBuilder<Tag> builder) => builder.HasIndex(t => t.Name, "UX_Name").IsUnique();
}
