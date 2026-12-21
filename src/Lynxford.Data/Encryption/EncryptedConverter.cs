using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Lynxford.Data;

internal sealed class EncryptedConverter<T>(string label, Func<T, string> format, Func<string, T> parse)
    : ValueConverter<T, string>(
        value => FieldEncryption.Keys.Encrypt(label, format(value)),
        stored => parse(FieldEncryption.Keys.Decrypt(label, stored)));
