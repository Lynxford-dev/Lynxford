using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Email;

internal sealed class EmailPictureConfiguration : IEntityTypeConfiguration<EmailPicture>
{
    public void Configure(EntityTypeBuilder<EmailPicture> builder)
    {
        builder.ToTable("EmailPictures", ModelBuilderExtensions.Schema);
        builder.Property(p => p.Id).HasMaxLength(64);
        builder.Property(p => p.ContentType).HasMaxLength(32);
    }
}
