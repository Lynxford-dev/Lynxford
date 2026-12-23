using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Timings;

internal sealed class OperationProblemConfiguration : IEntityTypeConfiguration<OperationProblem>
{
    public void Configure(EntityTypeBuilder<OperationProblem> builder)
    {
        builder.ToTable("OperationProblems", ModelBuilderExtensions.Schema);
        builder.Property<long>("Id");
        builder.HasKey("Id");
        builder.HasIndex(p => p.At);
        builder.Property(p => p.Operation).HasMaxLength(TimingsBuffer.LongestName);
        builder.Property(p => p.Outcome).HasMaxLength(50);
        builder.Property(p => p.ErrorType).HasMaxLength(TimingsBuffer.LongestName);
        builder.Property(p => p.UserId).HasMaxLength(TimingsBuffer.LongestUserId);
    }
}
