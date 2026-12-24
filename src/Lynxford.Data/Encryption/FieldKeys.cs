using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Lynxford.Data;

/// <summary>
/// The keys that encrypt columns marked <see cref="EncryptedPropertyExtensions.Encrypted"/>, by version number. The
/// highest version encrypts; older ones stay to read rows saved before a new key was added.
/// </summary>
/// <remarks>
/// A stored value is <c>"e1:" + base64(version | nonce | ciphertext | tag)</c>: AES-256-GCM, and the column's label as
/// associated data, so a value copied into another column does not open.
/// </remarks>
public sealed class FieldKeys
{
    private const string Prefix = "e1:";
    private const int KeyBytes = 32;
    private const int VersionBytes = 4;
    private const int NonceBytes = 12;
    private const int TagBytes = 16;
    private const int HeaderBytes = VersionBytes + NonceBytes;

    private readonly Dictionary<int, byte[]> keys;
    private readonly byte[] lookupKey;

    /// <summary>Creates the key set from 32-byte keys by version and a separate 32-byte key for lookup hashes.</summary>
    public FieldKeys(IReadOnlyDictionary<int, byte[]> keys, byte[] lookupKey)
    {
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(lookupKey);
        if (keys.Count == 0)
            throw new ArgumentException("At least one key is needed.", nameof(keys));
        if (keys.Values.Append(lookupKey).Any(k => k.Length != KeyBytes))
            throw new ArgumentException("Every key must be 32 bytes.", nameof(keys));

        this.keys = keys.ToDictionary(k => k.Key, k => k.Value.ToArray());
        this.lookupKey = lookupKey.ToArray();
        Current = keys.Keys.Max();
    }

    /// <summary>The version that encrypts new values.</summary>
    public int Current { get; }

    /// <summary>Encrypts <paramref name="text"/> for the column labeled <paramref name="label"/>.</summary>
    public string Encrypt(string label, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var plain = Encoding.UTF8.GetBytes(text);
        var payload = new byte[HeaderBytes + plain.Length + TagBytes];
        BinaryPrimitives.WriteInt32BigEndian(payload, Current);
        RandomNumberGenerator.Fill(payload.AsSpan(VersionBytes, NonceBytes));

        using var aes = new AesGcm(keys[Current], TagBytes);
        aes.Encrypt(payload.AsSpan(VersionBytes, NonceBytes), plain, payload.AsSpan(HeaderBytes, plain.Length),
            payload.AsSpan(HeaderBytes + plain.Length), Encoding.UTF8.GetBytes(label));
        return Prefix + Convert.ToBase64String(payload);
    }

    /// <summary>
    /// Decrypts a value of the column labeled <paramref name="label"/>; throws <see cref="CryptographicException"/> when
    /// it is not encrypted, was changed, belongs to another column or needs a key that is not here.
    /// </summary>
    public string Decrypt(string label, string stored)
    {
        ArgumentNullException.ThrowIfNull(stored);
        if (!stored.StartsWith(Prefix, StringComparison.Ordinal))
            throw new CryptographicException($"{label} holds a value that is not encrypted.");
        byte[] payload;
        try
        {
            payload = Convert.FromBase64String(stored[Prefix.Length..]);
        }
        catch (FormatException ex)
        {
            throw new CryptographicException($"{label} holds a damaged value.", ex);
        }
        if (payload.Length < HeaderBytes + TagBytes)
            throw new CryptographicException($"{label} holds a value that is too short to be encrypted.");

        var version = BinaryPrimitives.ReadInt32BigEndian(payload);
        if (!keys.TryGetValue(version, out var key))
            throw new CryptographicException($"{label} was encrypted with key {version}, which is not configured.");

        var plain = new byte[payload.Length - HeaderBytes - TagBytes];
        using var aes = new AesGcm(key, TagBytes);
        aes.Decrypt(payload.AsSpan(VersionBytes, NonceBytes), payload.AsSpan(HeaderBytes, plain.Length),
            payload.AsSpan(HeaderBytes + plain.Length), plain, Encoding.UTF8.GetBytes(label));
        return Encoding.UTF8.GetString(plain);
    }

    /// <summary>
    /// A keyed hash of <paramref name="value"/> to find or keep unique an encrypted value: store it in a plain column
    /// beside the encrypted one and query that. The <paramref name="domain"/> (say <c>"telegram-id"</c>) keeps equal
    /// text of different kinds apart. It does not change when a new encryption key is added.
    /// </summary>
    public string LookupHash(string domain, string value)
    {
        ArgumentNullException.ThrowIfNull(domain);
        // With it, "a|b" + "c" and "a" + "b|c" would be one hash.
        if (domain.Contains('|', StringComparison.Ordinal))
            throw new ArgumentException("The domain cannot contain '|'.", nameof(domain));
        return Convert.ToHexString(HMACSHA256.HashData(lookupKey, Encoding.UTF8.GetBytes(domain + "|" + value)));
    }
}
