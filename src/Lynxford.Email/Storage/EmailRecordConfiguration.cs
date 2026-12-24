using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Email;

internal sealed class EmailRecordConfiguration : IEntityTypeConfiguration<EmailRecord>
{
    public void Configure(EntityTypeBuilder<EmailRecord> builder)
    {
        builder.ToTable("Emails", ModelBuilderExtensions.Schema);
        builder.Property(e => e.To).HasMaxLength(EmailRecordText.LongestAddress);
        builder.Property(e => e.RedirectedTo).HasMaxLength(EmailRecordText.LongestAddress);
        builder.Property(e => e.Letter).HasMaxLength(128);
        builder.Property(e => e.Purpose).HasMaxLength(64);
        builder.Property(e => e.ProviderId).HasMaxLength(EmailRecordText.LongestProviderId);
        builder.Property(e => e.Report).HasMaxLength(EmailRecordText.Longest);
        // By name: a row read in the database says what it is, and a new status cannot shift the old ones.
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
        builder.HasMany(e => e.Attempts).WithOne().HasForeignKey(a => a.EmailId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.Status, e.NextAttemptAt });
        builder.HasIndex(e => new { e.To, e.Letter, e.QueuedAt });
        builder.HasIndex(e => e.QueuedAt);
        builder.HasIndex(e => e.ProviderId);
    }
}
