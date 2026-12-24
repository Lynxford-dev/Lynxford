using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Notifications;

internal sealed class NoticeRecipientConfiguration : IEntityTypeConfiguration<NoticeRecipient>
{
    public void Configure(EntityTypeBuilder<NoticeRecipient> builder)
    {
        builder.ToTable("Recipients", ModelBuilderExtensions.Schema);
        // The user first: a feed is then one piece of the table, already in order.
        builder.HasKey(r => new { r.UserId, r.NoticeId });
    }
}
