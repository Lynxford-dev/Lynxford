using System.Globalization;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Lynxford.Data;

/// <summary>Marks a column as encrypted.</summary>
public static class EncryptedPropertyExtensions
{
    /// <summary>
    /// Stores the property encrypted with <see cref="FieldEncryption.Keys"/> and reads it back decrypted. Works for
    /// <c>string</c>, <c>bool</c>, <c>long</c> and <c>DateOnly</c>, nullable or not.
    /// The label is part of every stored value, so it is unique per column and never changes once rows exist. By default it
    /// is the path to the property: <c>"Client.Name"</c>, or <c>"Client.Director.Name"</c> inside an owned type.
    /// After renaming a class or a property that has rows, pass the old path as <paramref name="label"/>: without it the
    /// stored values no longer open.
    /// A query may read the column but not filter or sort by it; use a <see cref="FieldKeys.LookupHash"/> column for that.
    /// </summary>
    public static PropertyBuilder Encrypted(this PropertyBuilder property, string? label = null)
    {
        ArgumentNullException.ThrowIfNull(property);
        label ??= $"{PathOf(property.Metadata.DeclaringType)}.{property.Metadata.Name}";
        ArgumentException.ThrowIfNullOrWhiteSpace(label);

        var type = Nullable.GetUnderlyingType(property.Metadata.ClrType) ?? property.Metadata.ClrType;
        ValueConverter converter =
            type == typeof(string) ? new EncryptedConverter<string>(label, s => s, s => s)
            : type == typeof(bool) ? new EncryptedConverter<bool>(label, b => b ? "1" : "0", s => s == "1")
            : type == typeof(long) ? new EncryptedConverter<long>(label,
                l => l.ToString(CultureInfo.InvariantCulture), s => long.Parse(s, CultureInfo.InvariantCulture))
            : type == typeof(DateOnly) ? new EncryptedConverter<DateOnly>(label,
                d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                s => DateOnly.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture))
            : throw new NotSupportedException($"An encrypted column of type {type.Name} is not supported.");

        property.HasConversion(converter);
        // The stored value is longer than the plain one, so a length limit on the property would cut it.
        property.Metadata.SetMaxLength(null);
        property.HasAnnotation(FieldEncryption.Annotation, label);
        return property;
    }

    // An owned class may be used twice in one entity: its own name would give both columns one label.
    private static string PathOf(IReadOnlyTypeBase type) =>
        type is IReadOnlyEntityType entity && entity.FindOwnership() is { PrincipalToDependent: { } navigation }
            ? $"{PathOf(navigation.DeclaringEntityType)}.{navigation.Name}"
            : type.ClrType.Name;
}
