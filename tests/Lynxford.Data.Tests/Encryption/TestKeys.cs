namespace Lynxford.Data.Tests.Encryption;

// Fixed, made-up keys: key n is 32 bytes of the value n, the lookup key 32 bytes of 0xFF.
internal static class TestKeys
{
    public static FieldKeys Create(params int[] versions) => new(
        versions.ToDictionary(v => v, v => Enumerable.Repeat((byte)v, 32).ToArray()),
        Enumerable.Repeat((byte)0xFF, 32).ToArray());
}
