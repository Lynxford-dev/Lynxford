using Microsoft.EntityFrameworkCore;

namespace Lynxford.Notifications;

/// <summary>Puts the notices into the app's database.</summary>
public static class ModelBuilderExtensions
{
    internal const string Schema = "notifications";

    /// <summary>
    /// Adds the notices, who got them and what each user chose, in the schema <c>notifications</c>. Call it in <c>OnModelCreating</c> before
    /// <c>ApplyLynxfordConventions</c>, then add a migration.
    /// </summary>
    /// <param name="modelBuilder">The model.</param>
    /// <param name="encrypted">
    /// Stores the title and the text encrypted with <c>FieldEncryption.Keys</c>: for an app that encrypts the names of its clients, which would
    /// stand here in the open. Decide before there are rows.
    /// </param>
    public static ModelBuilder ApplyLynxfordNotifications(this ModelBuilder modelBuilder, bool encrypted = false)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        return modelBuilder
            .ApplyConfiguration(new NoticeRecordConfiguration(encrypted))
            .ApplyConfiguration(new NoticeRecipientConfiguration())
            .ApplyConfiguration(new NoticeChoiceConfiguration());
    }
}
