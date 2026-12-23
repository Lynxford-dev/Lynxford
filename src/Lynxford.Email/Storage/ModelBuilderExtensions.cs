using Microsoft.EntityFrameworkCore;

namespace Lynxford.Email;

/// <summary>Puts the letters into the app's database.</summary>
public static class ModelBuilderExtensions
{
    internal const string Schema = "email";

    /// <summary>
    /// Adds the tables of the queue and the journal, in the schema <c>email</c>. Call it in <c>OnModelCreating</c> before
    /// <c>ApplyLynxfordConventions</c>, then add a migration.
    /// </summary>
    public static ModelBuilder ApplyLynxfordEmail(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        return modelBuilder
            .ApplyConfiguration(new EmailRecordConfiguration())
            .ApplyConfiguration(new EmailAttemptConfiguration())
            .ApplyConfiguration(new EmailPictureConfiguration());
    }
}
