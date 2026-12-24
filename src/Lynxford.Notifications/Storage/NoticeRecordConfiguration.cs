using Lynxford.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Notifications;

internal sealed class NoticeRecordConfiguration(bool encrypted) : IEntityTypeConfiguration<NoticeRecord>
{
    public void Configure(EntityTypeBuilder<NoticeRecord> builder)
    {
        builder.ToTable("Notices", ModelBuilderExtensions.Schema);
        builder.Property(n => n.Kind).HasMaxLength(128);
        builder.Property(n => n.Title).HasMaxLength(NoticeRecord.LongestTitle);
        builder.Property(n => n.Text).HasMaxLength(NoticeRecord.LongestText);
        builder.Property(n => n.Link).HasMaxLength(NoticeRecord.LongestLink);
        builder.Property(n => n.Key).HasMaxLength(NoticeRecord.LongestKey);
        builder.Property(n => n.Scope).HasMaxLength(NoticeRecord.LongestKey);
        builder.HasMany(n => n.Recipients).WithOne(r => r.Notice).HasForeignKey(r => r.NoticeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(n => n.Key);
        builder.HasIndex(n => n.SentAt);
        if (!encrypted) return;
        builder.Property(n => n.Title).Encrypted("Notice.Title");
        builder.Property(n => n.Text).Encrypted("Notice.Text");
    }
}
