namespace Lynxford.Data.Tests.Model;

// Like a comment, but its link to the note says Restrict instead of cascade.
internal sealed class Attachment
{
    public int Id { get; set; }
    public Guid NoteId { get; set; }
    public string FileName { get; set; } = "";
}
