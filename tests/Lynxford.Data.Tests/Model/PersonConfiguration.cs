using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Data.Tests.Model;

internal sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.Property(p => p.Name).Encrypted("Person.Name");
        builder.Property(p => p.Phone).Encrypted("Person.Phone");
        builder.Property(p => p.Pensioner).Encrypted("Person.Pensioner");
        builder.Property(p => p.TelegramId).Encrypted("Person.TelegramId");
        builder.Property(p => p.BornOn).Encrypted("Person.BornOn");
        builder.HasIndex(p => p.PhoneHash).IsUnique();
    }
}
