using EntityFramework.Exceptions.Common;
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

    // The message of the index the database named, if it has one. Not by the exception's ConstraintName: that is the first
    // index in the model whose name the error text contains, so IX_Clients_Code answers for IX_Clients_CodeHash. Only the
    // refused entities' indexes count (two tables may use one index name), and the longest name found is the whole one.
    internal static string? DuplicateMessageOf(UniqueConstraintException refused)
    {
        var error = refused.InnerException?.Message ?? "";
        return refused.Entries
            .SelectMany(e => e.Metadata.GetIndexes())
            .Where(i => i.GetDatabaseName() is { } name && error.Contains(name, StringComparison.Ordinal))
            .MaxBy(i => i.GetDatabaseName()!.Length)
            ?.FindAnnotation(DuplicateMessage)?.Value as string;
    }
}
