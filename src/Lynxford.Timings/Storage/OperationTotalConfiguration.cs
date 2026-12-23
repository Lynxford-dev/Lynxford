using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Timings;

internal sealed class OperationTotalConfiguration : IEntityTypeConfiguration<OperationTotal>
{
    public void Configure(EntityTypeBuilder<OperationTotal> builder)
    {
        builder.ToTable("OperationTotals", ModelBuilderExtensions.Schema);
        builder.HasKey(t => new { t.Hour, t.Operation, t.Outcome, t.UpToMs });
        builder.Property(t => t.Operation).HasMaxLength(TimingsBuffer.LongestName);
        builder.Property(t => t.Outcome).HasMaxLength(50);
        builder.Property(t => t.UpToMs).ValueGeneratedNever();
    }
}
