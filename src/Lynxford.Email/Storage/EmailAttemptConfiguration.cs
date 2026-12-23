using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Email;

internal sealed class EmailAttemptConfiguration : IEntityTypeConfiguration<EmailAttempt>
{
    public void Configure(EntityTypeBuilder<EmailAttempt> builder)
    {
        builder.ToTable("EmailAttempts", ModelBuilderExtensions.Schema);
        builder.Property(a => a.Error).HasMaxLength(EmailRecordText.Longest);
    }
}
