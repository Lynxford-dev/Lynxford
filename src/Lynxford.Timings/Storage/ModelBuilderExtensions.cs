using Microsoft.EntityFrameworkCore;

namespace Lynxford.Timings;

/// <summary>Puts the timings into the app's database.</summary>
public static class ModelBuilderExtensions
{
    internal const string Schema = "timings";

    /// <summary>
    /// Adds the two tables, in the schema <c>timings</c>. Call it in <c>OnModelCreating</c> before
    /// <c>ApplyLynxfordConventions</c>, then add a migration.
    /// </summary>
    public static ModelBuilder ApplyLynxfordTimings(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        return modelBuilder
            .ApplyConfiguration(new OperationTotalConfiguration())
            .ApplyConfiguration(new OperationProblemConfiguration());
    }
}
