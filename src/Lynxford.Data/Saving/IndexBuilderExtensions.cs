using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lynxford.Data;

/// <summary>What to tell the user when a unique index refuses a save.</summary>
public static class IndexBuilderExtensions
{
    internal const string DuplicateMessage = "Lynxford:DuplicateMessage";

    /// <summary>
    /// The text <c>SaveAsync</c> reports when this unique index refuses a value: <c>HasIndex(c => c.Code).IsUnique()
    /// .HasDuplicateMessage("A client with this code already exists.")</c>. Said once, where the rule is, instead of in
    /// every handler that saves. The failure is then the app's own <see cref="FailureKind.Conflict"/>, without
    /// <see cref="FailureCodes.Duplicate"/>: an app that puts its own text over Lynxford's codes leaves it alone.
    /// </summary>
    public static IndexBuilder<T> HasDuplicateMessage<T>(this IndexBuilder<T> index, string message)
    {
        ArgumentNullException.ThrowIfNull(index);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        index.HasAnnotation(DuplicateMessage, message);
        return index;
    }

    // The message of the index the database named, if it has one.
    internal static string? DuplicateMessageOf(this DbContext db, string? indexName) =>
        indexName is null ? null : db.Model.GetEntityTypes()
            .SelectMany(t => t.GetIndexes())
            .FirstOrDefault(i => i.GetDatabaseName() == indexName)
            ?.FindAnnotation(DuplicateMessage)?.Value as string;
}
