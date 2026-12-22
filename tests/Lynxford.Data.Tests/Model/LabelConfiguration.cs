using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Data.Tests.Model;

internal sealed class LabelConfiguration : IEntityTypeConfiguration<Label>
{
    // One name begins with the other, and Tag's index is called UX_Name too: the message must still be the right one.
    public void Configure(EntityTypeBuilder<Label> builder)
    {
        builder.HasIndex(l => l.Name, "UX_Name").IsUnique().HasDuplicateMessage(Label.Taken);
        builder.HasIndex(l => l.NameHash, "UX_NameHash").IsUnique().HasDuplicateMessage(Label.HashTaken);
    }
}
