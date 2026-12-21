using System.Security.Cryptography;

namespace Lynxford.Data.Tests.Encryption;

public class FieldKeysTests
{
    private readonly FieldKeys keys = TestKeys.Create(1);

    [Fact]
    public void A_value_round_trips_and_carries_no_plaintext()
    {
        var stored = keys.Encrypt("Person.Name", "Jane Doe");

        Assert.StartsWith("e1:", stored, StringComparison.Ordinal);
        Assert.DoesNotContain("Jane", stored, StringComparison.Ordinal);
        Assert.Equal("Jane Doe", keys.Decrypt("Person.Name", stored));
    }

    // Cyrillic is two bytes per letter in UTF-8, the emoji four.
    [Theory]
    [InlineData("Олена Петренко")]
    [InlineData("Zoë 🙂")]
    [InlineData("")]
    public void A_value_that_is_not_plain_ascii_or_is_empty_round_trips(string text) =>
        Assert.Equal(text, keys.Decrypt("Person.Name", keys.Encrypt("Person.Name", text)));

    [Fact]
    public void The_same_value_is_stored_differently_every_time() =>
        Assert.NotEqual(keys.Encrypt("Person.Name", "Jane Doe"), keys.Encrypt("Person.Name", "Jane Doe"));

    [Fact]
    public void A_value_copied_into_another_column_does_not_open()
    {
        var stored = keys.Encrypt("Person.Name", "Jane Doe");

        Assert.ThrowsAny<CryptographicException>(() => keys.Decrypt("Person.Phone", stored));
    }

    [Fact]
    public void A_changed_value_does_not_open()
    {
        var bytes = Convert.FromBase64String(keys.Encrypt("Person.Name", "Jane Doe")[3..]);
        bytes[^1] ^= 1;

        Assert.ThrowsAny<CryptographicException>(() => keys.Decrypt("Person.Name", "e1:" + Convert.ToBase64String(bytes)));
    }

    [Fact]
    public void A_plain_value_does_not_open() =>
        Assert.Throws<CryptographicException>(() => keys.Decrypt("Person.Name", "Jane Doe"));

    [Fact]
    public void After_a_new_key_is_added_old_values_still_open_and_new_ones_use_the_new_key()
    {
        var old = keys.Encrypt("Person.Name", "Jane Doe");
        var rotated = TestKeys.Create(1, 2);

        Assert.Equal("Jane Doe", rotated.Decrypt("Person.Name", old));
        Assert.Equal(2, rotated.Current);
        Assert.Throws<CryptographicException>(() => keys.Decrypt("Person.Name", rotated.Encrypt("Person.Name", "Jane Doe")));
    }

    [Fact]
    public void A_lookup_hash_is_stable_across_keys_and_differs_by_domain()
    {
        Assert.Equal(keys.LookupHash("phone", "380501234567"), TestKeys.Create(1, 2).LookupHash("phone", "380501234567"));
        Assert.NotEqual(keys.LookupHash("phone", "380501234567"), keys.LookupHash("telegram-id", "380501234567"));
    }

    // Pinned values, computed outside Lynxford (.NET AesGcm, Python hmac): stored data and hashes must open and match
    // forever, including rows written in this format before Lynxford.
    [Fact]
    public void A_value_stored_in_the_published_format_still_opens() =>
        Assert.Equal("Jane Doe", keys.Decrypt("Person.Name", "e1:AAAAAQABAgMEBQYHCAkKC/HH+0MAumkcswLv+vzRd3/70Nz0uw3bpA=="));

    [Fact]
    public void A_lookup_hash_never_changes_for_the_same_key() =>
        Assert.Equal("87D78346C7F666E432E6991182FF6F85D3CEEC2AF3480A492D4CF5C46B15855E", keys.LookupHash("phone", "380501234567"));

    [Fact]
    public void Keys_must_be_32_bytes() =>
        Assert.Throws<ArgumentException>(() => new FieldKeys(new Dictionary<int, byte[]> { [1] = new byte[16] }, new byte[32]));
}
