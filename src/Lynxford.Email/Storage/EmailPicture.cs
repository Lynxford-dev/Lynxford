namespace Lynxford.Email;

// A picture is stored once however many letters show it; a letter names it by its hash (cid:…).
internal sealed class EmailPicture
{
    public required string Id { get; init; }

    public required byte[] Content { get; init; }

    public required string ContentType { get; init; }

    public required DateTime UsedAt { get; init; }
}
