using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Data.Tests.Model;

internal sealed class ParcelConfiguration : IEntityTypeConfiguration<Parcel>
{
    public void Configure(EntityTypeBuilder<Parcel> builder)
    {
        builder.OwnsOne(p => p.Route, r => r.OwnsOne(x => x.To));
        builder.OwnsMany(p => p.Items);
    }
}
