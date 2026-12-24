using System.Reflection;
using System.Security.Cryptography;

namespace Lynxford.Email;

/// <summary>
/// A picture that travels inside the letter: a logo. It needs no public address, and mail programs show it without asking.
/// PNG, JPEG or GIF: they draw no SVG and no WebP.
/// </summary>
public sealed class LetterPicture
{
    private static readonly string[] Drawn = ["image/png", "image/jpeg", "image/gif"];

    /// <summary>A picture from its bytes.</summary>
    public LetterPicture(byte[] content, string contentType)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!Drawn.Contains(contentType))
            throw new ArgumentException($"Mail programs do not show {contentType}: use PNG, JPEG or GIF.", nameof(contentType));
        Content = content;
        ContentType = contentType;
        Id = Convert.ToHexStringLower(SHA256.HashData(content));
    }

    /// <summary>The name of the picture in the letter: a hash of it, so the same logo is stored once for all letters.</summary>
    public string Id { get; }

    /// <summary>The file.</summary>
    public ReadOnlyMemory<byte> Content { get; }

    /// <summary><c>image/png</c>, <c>image/jpeg</c> or <c>image/gif</c>.</summary>
    public string ContentType { get; }

    internal string MailUrl => $"cid:{Id}";

    internal string DataUrl => $"data:{ContentType};base64,{Convert.ToBase64String(Content.Span)}";

    /// <summary>
    /// A PNG, JPEG or GIF embedded in an assembly (<c>&lt;EmbeddedResource Include="logo.png" /&gt;</c>). Read it once into a static field.
    /// </summary>
    /// <param name="assembly">The assembly.</param>
    /// <param name="name">The end of the resource's name: <c>logo.png</c>.</param>
    public static LetterPicture FromResource(Assembly assembly, string name)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var full = assembly.GetManifestResourceNames().Where(n => n == name || n.EndsWith("." + name, StringComparison.Ordinal)).ToList() is [var one] ? one
            : throw new InvalidOperationException($"{assembly.GetName().Name} has no embedded resource {name}, or has several.");
        using var stream = assembly.GetManifestResourceStream(full)!;
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return new(copy.ToArray(), Path.GetExtension(name).ToUpperInvariant() switch
        {
            ".JPG" or ".JPEG" => "image/jpeg",
            ".GIF" => "image/gif",
            ".PNG" => "image/png",
            var other => throw new ArgumentException($"Mail programs do not show {other}: use PNG, JPEG or GIF.", nameof(name)),
        });
    }
}
