namespace Lynxford.Email;

// The pictures a letter turned out to use while it was drawn.
internal sealed class LetterPictures
{
    private readonly Dictionary<string, LetterPicture> pictures = [];

    public IReadOnlyList<LetterPicture> All => [.. pictures.Values];

    public string Add(LetterPicture picture)
    {
        pictures[picture.Id] = picture;
        return picture.MailUrl;
    }
}
