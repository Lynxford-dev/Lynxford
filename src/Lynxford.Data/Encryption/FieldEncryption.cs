namespace Lynxford.Data;

/// <summary>The keys every encrypted column uses, set once at startup.</summary>
public static class FieldEncryption
{
    // ponytail: static, because an EF value converter is built with the model and cannot reach DI.
    private static FieldKeys? keys;

    internal const string Annotation = "Lynxford:Encrypted";

    /// <summary>The configured keys; throws until <see cref="Configure"/> is called.</summary>
    public static FieldKeys Keys =>
        keys ?? throw new InvalidOperationException("Call FieldEncryption.Configure at startup, before the first query.");

    /// <summary>Sets the keys. Call it at startup, before the first query reads an encrypted column.</summary>
    public static void Configure(FieldKeys fieldKeys)
    {
        ArgumentNullException.ThrowIfNull(fieldKeys);
        keys = fieldKeys;
    }
}
