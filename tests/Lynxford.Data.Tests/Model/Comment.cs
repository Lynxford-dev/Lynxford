namespace Lynxford.Data.Tests.Model;

// A child of a note that is not soft-deleted itself.
internal sealed class Comment
{
    public int Id { get; set; }
    public Guid NoteId { get; set; }
    public string Text { get; set; } = "";
}
