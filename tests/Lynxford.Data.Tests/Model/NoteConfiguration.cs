using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Data.Tests.Model;

internal sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.OwnsOne(n => n.Address);
        builder.Property(n => n.Text).IsConcurrencyToken();
        // Comments keep EF's default for a required link (cascade); attachments opt out of it.
        builder.HasMany(n => n.Comments).WithOne().HasForeignKey(c => c.NoteId);
        builder.HasMany(n => n.Attachments).WithOne().HasForeignKey(a => a.NoteId).OnDelete(DeleteBehavior.Restrict);
    }
}
