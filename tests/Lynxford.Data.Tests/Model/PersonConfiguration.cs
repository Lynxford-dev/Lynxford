using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Data.Tests.Model;

internal sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.Property(p => p.Name).Encrypted();
        builder.Property(p => p.Phone).Encrypted();
        builder.Property(p => p.Pensioner).Encrypted();
        builder.Property(p => p.TelegramId).Encrypted();
        builder.Property(p => p.BornOn).Encrypted();
        builder.HasIndex(p => p.PhoneHash).IsUnique();
    }
}
