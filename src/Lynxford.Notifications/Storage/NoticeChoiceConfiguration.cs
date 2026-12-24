using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Notifications;

internal sealed class NoticeChoiceConfiguration : IEntityTypeConfiguration<NoticeChoice>
{
    public void Configure(EntityTypeBuilder<NoticeChoice> builder)
    {
        builder.ToTable("Choices", ModelBuilderExtensions.Schema);
        builder.HasKey(c => new { c.UserId, c.Kind, c.Channel });
        builder.Property(c => c.Kind).HasMaxLength(128);
        builder.Property(c => c.Channel).HasConversion<string>().HasMaxLength(16);
    }
}
